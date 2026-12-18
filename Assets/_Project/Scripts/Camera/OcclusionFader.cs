using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.CameraRig
{
    // Hides walls, roofs and props that sit between the camera and the player, so the player is never covered.
    // Hidden walls and props still cast shadows, so the room keeps its look. Roofs vanish completely (no shadow either),
    // otherwise the whole room below would stay dark. They come back shortly after the way is free.
    public class OcclusionFader : MonoBehaviour
    {
        const float RefreshSeconds = 1.0f;
        const float ReleaseDelay = 0.18f;
        const float MaxBlockerSize = 14f;

        Transform target;
        Camera cam;
        float nextRefresh;
        readonly List<Renderer> candidates = new List<Renderer>();
        readonly Dictionary<Renderer, Hidden> hidden = new Dictionary<Renderer, Hidden>();
        readonly List<Renderer> release = new List<Renderer>();
        readonly List<Renderer> blockers = new List<Renderer>();
        readonly HashSet<Renderer> wanted = new HashSet<Renderer>();

        struct Hidden
        {
            public ShadowCastingMode mode;
            public float lastBlocking;
        }

        public void Init(Transform player)
        {
            target = player;
            cam = GetComponent<Camera>();
            Refresh();
        }

        void OnDisable()
        {
            foreach (var pair in hidden)
                if (pair.Key != null)
                    Restore(pair.Key, pair.Value.mode);
            hidden.Clear();
        }

        // Roof pieces (and their gables) of the buildings: "Deco_Roof*" / "Deco_Gable*".
        static bool IsRoof(string n) => n.StartsWith("Deco_Roof") || n.StartsWith("Deco_Gable");

        static void Restore(Renderer r, ShadowCastingMode mode)
        {
            r.shadowCastingMode = mode;
            r.forceRenderingOff = false;
        }

        void Refresh()
        {
            nextRefresh = Time.time + RefreshSeconds;
            candidates.Clear();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.GetComponentInParent<Dustline.Characters.CharacterVisual>() != null)
                    continue;
                if (r.GetComponentInParent<TextMesh>() != null || r.GetComponent<TextMesh>() != null)
                    continue;

                Bounds b = r.bounds;
                // the ground and flat floor pieces never hide anything
                if (b.size.y < 0.35f && b.max.y < 1.2f)
                    continue;
                if (r.name.StartsWith("Floor") || r.name.StartsWith("Ground"))
                    continue;
                // merged scenery (grass, terrain) spans the whole level: as a blocker it would hide everything it touches
                if (b.size.x > MaxBlockerSize || b.size.z > MaxBlockerSize)
                    continue;
                candidates.Add(r);
            }
        }

        void LateUpdate()
        {
            if (target == null || cam == null)
                return;

            if (Time.time >= nextRefresh)
                Refresh();

            Vector3 toCamera = -cam.transform.forward;
            Vector3 right = cam.transform.right;
            Vector3 center = target.position + Vector3.up * 0.9f;
            float now = Time.time;

            blockers.Clear();
            foreach (Renderer r in candidates)
            {
                if (r == null || !r.enabled)
                    continue;

                if (Blocks(r.bounds, center, toCamera, right))
                    blockers.Add(r);
            }

            // windows, pegs and signs on a hidden wall go with it, so nothing floats in the air
            wanted.Clear();
            foreach (Renderer r in blockers)
                wanted.Add(r);
            foreach (Renderer r in candidates)
            {
                if (r == null || !r.enabled || wanted.Contains(r))
                    continue;

                Bounds rb = r.bounds;
                rb.Expand(0.05f);
                foreach (Renderer blocker in blockers)
                {
                    if (blocker.bounds.Intersects(rb) && rb.center.y > 0.25f && IsAttachment(r.name))
                    {
                        wanted.Add(r);
                        break;
                    }
                }
            }

            foreach (Renderer r in wanted)
            {
                if (!hidden.ContainsKey(r))
                {
                    hidden[r] = new Hidden { mode = r.shadowCastingMode, lastBlocking = now };
                    if (IsRoof(r.name))
                        r.forceRenderingOff = true;
                    else
                        r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
                else
                {
                    Hidden h = hidden[r];
                    h.lastBlocking = now;
                    hidden[r] = h;
                }
            }

            release.Clear();
            foreach (var pair in hidden)
                if (pair.Key == null || now - pair.Value.lastBlocking > ReleaseDelay)
                    release.Add(pair.Key);

            foreach (Renderer r in release)
            {
                if (r != null)
                    Restore(r, hidden[r].mode);
                hidden.Remove(r);
            }
        }

        static bool IsAttachment(string n) => n.StartsWith("Deco") || n.StartsWith("Prop") || n.StartsWith("Window") || n.StartsWith("Peg") || n.StartsWith("Sign") || n.StartsWith("Rack");

        // True if the line from the player towards the camera passes through the bounds (three lines side by side).
        static bool Blocks(Bounds bounds, Vector3 center, Vector3 toCamera, Vector3 right)
        {
            // slightly larger, so a wall right next to the player also gives way
            bounds.Expand(0.15f);
            for (int i = -1; i <= 1; i++)
            {
                var ray = new Ray(center + right * (i * 0.35f), toCamera);
                if (bounds.IntersectRay(ray, out float distance) && distance > 0f)
                    return true;
                if (bounds.Contains(ray.origin))
                    return true;
            }

            return false;
        }
    }
}
