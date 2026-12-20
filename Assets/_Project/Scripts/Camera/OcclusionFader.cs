using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.CameraRig
{
    // Keeps the player visible behind walls, roofs and props: whatever stands between the camera and the player turns
    // see-through (Dustline/Ghost), and with it the whole set piece it belongs to, so a building never loses just one half.
    public class OcclusionFader : MonoBehaviour
    {
        const float RefreshSeconds = 1.0f;
        const float ReleaseDelay = 0.18f;
        const float MaxBlockerSize = 14f;
        const float GhostOpacity = 0.22f;
        const float FadeSpeed = 6f;

        static readonly int FadeId = Shader.PropertyToID("_Fade");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");

        Transform target;
        Camera cam;
        Material ghostTemplate;
        float nextRefresh;
        readonly List<Renderer> candidates = new List<Renderer>();
        readonly Dictionary<Renderer, Transform> groupOf = new Dictionary<Renderer, Transform>();
        readonly Dictionary<Transform, List<Renderer>> members = new Dictionary<Transform, List<Renderer>>();
        readonly Dictionary<Transform, Faded> faded = new Dictionary<Transform, Faded>();
        readonly Dictionary<Material, Material> ghosts = new Dictionary<Material, Material>();
        readonly HashSet<Transform> blocking = new HashSet<Transform>();
        readonly List<Transform> release = new List<Transform>();
        MaterialPropertyBlock block;

        sealed class Faded
        {
            public readonly List<Renderer> renderers = new List<Renderer>();
            public readonly List<Material[]> materials = new List<Material[]>();
            public readonly List<ShadowCastingMode> shadows = new List<ShadowCastingMode>();
            public float opacity = 1f;
            public float lastBlocking;
        }

        public void Init(Transform player)
        {
            target = player;
            cam = GetComponent<Camera>();
            ghostTemplate = Resources.Load<Material>("Fx/Ghost");
            Refresh();
        }

        void OnDisable()
        {
            foreach (var pair in faded)
                Restore(pair.Value);
            faded.Clear();
        }

        void OnDestroy()
        {
            foreach (var pair in ghosts)
                if (pair.Value != null)
                    Destroy(pair.Value);
            ghosts.Clear();
        }

        // Roof pieces (and their gables) of the buildings: "Deco_Roof*" / "Deco_Gable*".
        static bool IsRoof(string n) => n.StartsWith("Deco_Roof") || n.StartsWith("Deco_Gable");

        // The set piece a renderer belongs to: the child of a scene root it sits under ("Raid Props/Ruin").
        static Transform GroupOf(Transform t)
        {
            while (t.parent != null && t.parent.parent != null)
                t = t.parent;
            return t;
        }

        void Refresh()
        {
            nextRefresh = Time.time + RefreshSeconds;
            candidates.Clear();
            groupOf.Clear();
            members.Clear();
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
                // the forest around the map stands behind the walls and never covers the player
                if (r.name.StartsWith("Forest"))
                    continue;
                // merged low clutter of the suburbs (fences, cars, beds): fading a whole 16 m chunk would look broken,
                // the tall things that can hide the player stay single and fade on their own
                if (r.name.StartsWith("Chunk "))
                    continue;
                // merged scenery (grass, terrain) spans the whole level: as a blocker it would hide everything it touches
                if (b.size.x > MaxBlockerSize || b.size.z > MaxBlockerSize)
                    continue;

                candidates.Add(r);
                Transform group = GroupOf(r.transform);
                groupOf[r] = group;
                if (!members.TryGetValue(group, out List<Renderer> list))
                    members[group] = list = new List<Renderer>();
                list.Add(r);
            }
        }

        void LateUpdate()
        {
            if (target == null || cam == null || ghostTemplate == null)
                return;

            if (Time.time >= nextRefresh)
                Refresh();

            Vector3 toCamera = -cam.transform.forward;
            Vector3 right = cam.transform.right;
            Vector3 center = target.position + Vector3.up * 0.9f;
            float now = Time.time;

            blocking.Clear();
            foreach (Renderer r in candidates)
            {
                if (r != null && r.enabled && Blocks(r.bounds, center, toCamera, right))
                    blocking.Add(groupOf[r]);
            }

            foreach (Transform group in blocking)
            {
                if (group == null)
                    continue;
                if (!faded.TryGetValue(group, out Faded f))
                    faded[group] = f = Ghost(members[group]);
                f.lastBlocking = now;
            }

            release.Clear();
            foreach (var pair in faded)
            {
                Faded f = pair.Value;
                bool wanted = pair.Key != null && now - f.lastBlocking <= ReleaseDelay;
                f.opacity = Mathf.MoveTowards(f.opacity, wanted ? GhostOpacity : 1f, FadeSpeed * Time.unscaledDeltaTime);
                if (!wanted && f.opacity >= 1f)
                    release.Add(pair.Key);
                else
                    Apply(f);
            }

            foreach (Transform group in release)
            {
                Restore(faded[group]);
                faded.Remove(group);
            }
        }

        Faded Ghost(List<Renderer> renderers)
        {
            var f = new Faded();
            foreach (Renderer r in renderers)
            {
                if (r == null)
                    continue;

                Material[] original = r.sharedMaterials;
                var swapped = new Material[original.Length];
                for (int i = 0; i < original.Length; i++)
                    swapped[i] = GhostOf(original[i]);

                f.renderers.Add(r);
                f.materials.Add(original);
                f.shadows.Add(r.shadowCastingMode);
                r.sharedMaterials = swapped;
                // a faded roof lets the light in, otherwise the room below stays dark
                if (IsRoof(r.name))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }

            return f;
        }

        Material GhostOf(Material source)
        {
            if (source == null)
                return ghostTemplate;
            if (ghosts.TryGetValue(source, out Material ghost))
                return ghost;

            ghost = new Material(ghostTemplate) { name = source.name + " (ghost)" };
            if (source.HasProperty(BaseColorId))
                ghost.SetColor(BaseColorId, source.GetColor(BaseColorId));
            if (source.HasProperty(BaseMapId))
                ghost.SetTexture(BaseMapId, source.GetTexture(BaseMapId));
            ghosts[source] = ghost;
            return ghost;
        }

        void Apply(Faded f)
        {
            block ??= new MaterialPropertyBlock();
            foreach (Renderer r in f.renderers)
            {
                if (r == null)
                    continue;
                r.GetPropertyBlock(block);
                block.SetFloat(FadeId, f.opacity);
                r.SetPropertyBlock(block);
            }
        }

        static void Restore(Faded f)
        {
            for (int i = 0; i < f.renderers.Count; i++)
            {
                Renderer r = f.renderers[i];
                if (r == null)
                    continue;
                r.sharedMaterials = f.materials[i];
                r.shadowCastingMode = f.shadows[i];
                r.SetPropertyBlock(null);
            }
        }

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
