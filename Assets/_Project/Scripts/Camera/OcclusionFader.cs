using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.CameraRig
{
    // Keeps the player visible behind walls, roofs and props: whatever stands between the camera and the player turns
    // see-through (Dustline/Ghost), and with it the whole set piece it belongs to, so a building never loses just one half.
    public partial class OcclusionFader : MonoBehaviour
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
        // merged camp meshes: the boxes of the parts that can block the view (see Dustline.Hub.MergedBoundsHint)
        readonly Dictionary<Renderer, Bounds[]> partBounds = new Dictionary<Renderer, Bounds[]>();
        readonly List<Bounds> boundsScratch = new List<Bounds>();
        readonly Dictionary<Renderer, Transform> groupOf = new Dictionary<Renderer, Transform>();
        readonly Dictionary<Transform, List<Renderer>> members = new Dictionary<Transform, List<Renderer>>();
        readonly Dictionary<Transform, Faded> faded = new Dictionary<Transform, Faded>();
        readonly Dictionary<Material, Material> ghosts = new Dictionary<Material, Material>();
        // a ghost or holed material back to the solid one: nobody ever takes a see-through material for the original
        readonly Dictionary<Material, Material> solidOf = new Dictionary<Material, Material>();
        readonly HashSet<Transform> blocking = new HashSet<Transform>();
        readonly List<Transform> release = new List<Transform>();
        MaterialPropertyBlock block;

        sealed class Faded
        {
            public readonly List<Renderer> renderers = new List<Renderer>();
            public readonly List<Material[]> materials = new List<Material[]>();
            public readonly List<ShadowCastingMode> shadows = new List<ShadowCastingMode>();
            public float opacity = 1f;
            public float target = GhostOpacity;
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
            StandBack(null);
            CloseHouses();
            DropPeople();
            foreach (var pair in faded)
                Restore(pair.Value);
            faded.Clear();
            foreach (var pair in held)
            {
                if (pair.Value.Ghosts != null)
                    Restore(pair.Value.Ghosts);
                foreach (Renderer r in pair.Value.Hidden)
                    if (r != null)
                        r.enabled = true;
            }
            held.Clear();
        }

        void OnDestroy()
        {
            foreach (var pair in ghosts)
                if (pair.Value != null)
                    Destroy(pair.Value);
            ghosts.Clear();
            foreach (var pair in holed)
                if (pair.Value != null)
                    Destroy(pair.Value);
            holed.Clear();
            solidOf.Clear();
            DropEntrances();
            DropShades();
        }

        // Roof pieces (and their gables) of the buildings: "Deco_Roof*" / "Deco_Gable*".
        static bool IsRoof(string n) => n.StartsWith("Deco_Roof") || n.StartsWith("Deco_Gable");

        // The set piece a renderer belongs to: the nearest FadeGroup above it, else the child of a scene root it sits
        // under ("Raid Props/Ruin").
        static Transform GroupOf(Transform t)
        {
            FadeGroup marked = t.GetComponentInParent<FadeGroup>();
            if (marked != null)
                return marked.transform;
            while (t.parent != null && t.parent.parent != null)
                t = t.parent;
            return t;
        }

        // In a building every renderer stands for itself: its walls and its room belong to the cutaway, and a door leaf or a
        // crate that covers the player must never take the whole house with it.
        Transform FadesWith(Renderer r)
        {
            if (houseOf.ContainsKey(r))
                return r.transform;
            Transform group = GroupOf(r.transform);
            return houseRoots.Contains(group) ? r.transform : group;
        }

        // ----- held renderers (the cutaway of a building the player stands in) -----

        sealed class Held
        {
            public Faded Ghosts;
            public readonly List<Renderer> Hidden = new List<Renderer>();
            public readonly HashSet<Renderer> Keep = new HashSet<Renderer>();
            public bool Active = true;
        }

        readonly Dictionary<object, Held> held = new Dictionary<object, Held>();
        readonly List<object> heldDone = new List<object>();

        // While held: hidden renderers are switched off, ghosted ones fade like a blocker, kept ones never fade.
        // The same owner can call again every frame; Release lets everything come back.
        public void Hold(object owner, IEnumerable<Renderer> hidden, IEnumerable<Renderer> ghosted, IEnumerable<Renderer> keep)
        {
            if (held.TryGetValue(owner, out Held h) && h.Active)
                return;
            if (h != null)
                Restore(h.Ghosts);

            h = new Held();
            var ghostList = new List<Renderer>();
            foreach (Renderer r in ghosted)
                if (r != null)
                    ghostList.Add(r);
            var hiddenList = new List<Renderer>(hidden);

            // a group the normal fading already ghosted gives its renderers back first, so nothing is swapped twice
            release.Clear();
            foreach (var pair in faded)
                if (pair.Value.renderers.Exists(r => ghostList.Contains(r) || hiddenList.Contains(r)))
                    release.Add(pair.Key);
            foreach (Transform group in release)
            {
                Restore(faded[group]);
                faded.Remove(group);
            }
            GiveBack(ghostList);
            GiveBack(hiddenList);
            if (ghostTemplate != null)
                h.Ghosts = Ghost(ghostList);
            foreach (Renderer r in hiddenList)
            {
                if (r == null)
                    continue;
                r.enabled = false;
                h.Hidden.Add(r);
            }

            foreach (Renderer r in ghostList)
                h.Keep.Add(r);
            foreach (Renderer r in keep)
                if (r != null)
                    h.Keep.Add(r);
            foreach (Renderer r in h.Hidden)
                h.Keep.Add(r);
            held[owner] = h;
        }

        public void Release(object owner)
        {
            if (!held.TryGetValue(owner, out Held h) || !h.Active)
                return;
            h.Active = false;
            foreach (Renderer r in h.Hidden)
                if (r != null)
                    r.enabled = true;
        }

        // also while a released cutaway is still fading back, so the normal fading does not grab the same renderers
        bool IsHeld(Renderer r)
        {
            foreach (var pair in held)
                if (pair.Value.Keep.Contains(r))
                    return true;
            return false;
        }

        void UpdateHeld()
        {
            heldDone.Clear();
            foreach (var pair in held)
            {
                Held h = pair.Value;
                if (h.Ghosts == null)
                {
                    if (!h.Active)
                        heldDone.Add(pair.Key);
                    continue;
                }

                h.Ghosts.opacity = Mathf.MoveTowards(h.Ghosts.opacity, h.Active ? GhostOpacity : 1f, FadeSpeed * Time.unscaledDeltaTime);
                if (!h.Active && h.Ghosts.opacity >= 1f)
                {
                    Restore(h.Ghosts);
                    heldDone.Add(pair.Key);
                }
                else
                {
                    Apply(h.Ghosts);
                }
            }

            foreach (object owner in heldDone)
                held.Remove(owner);
        }

        void Refresh()
        {
            nextRefresh = Time.time + RefreshSeconds;
            candidates.Clear();
            partBounds.Clear();
            groupOf.Clear();
            members.Clear();
            FindHouses();
            ForgetSightings();
            foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
            {
                if (r.GetComponentInParent<Dustline.Characters.CharacterVisual>() != null)
                    continue;
                if (r.GetComponentInParent<StaysSolid>() != null)
                    continue;
                if (r.GetComponentInParent<TextMesh>() != null || r.GetComponent<TextMesh>() != null)
                    continue;

                Bounds b = r.bounds;
                if (r.name.StartsWith("Floor") || r.name.StartsWith("Ground"))
                    continue;
                // a merged mesh keeps the boxes of its parts: only the parts that could hide the player count
                if (r.TryGetComponent(out Dustline.Hub.MergedBoundsHint hint))
                {
                    boundsScratch.Clear();
                    hint.WorldBounds(boundsScratch);
                    bool marked = r.GetComponentInParent<FadeGroup>() != null;
                    var blockers = new List<Bounds>();
                    foreach (Bounds part in boundsScratch)
                    {
                        if (part.size.y < 0.35f && part.max.y < 1.2f)
                            continue;
                        if ((part.size.x > MaxBlockerSize || part.size.z > MaxBlockerSize) && !marked)
                            continue;
                        blockers.Add(part);
                    }

                    if (blockers.Count == 0)
                        continue;
                    partBounds[r] = blockers.ToArray();
                    candidates.Add(r);
                    Transform mergedGroup = FadesWith(r);
                    groupOf[r] = mergedGroup;
                    if (!members.TryGetValue(mergedGroup, out List<Renderer> mergedList))
                        members[mergedGroup] = mergedList = new List<Renderer>();
                    mergedList.Add(r);
                    continue;
                }

                // the ground and flat floor pieces never hide anything
                if (b.size.y < 0.35f && b.max.y < 1.2f)
                    continue;
                // the forest around the map stands behind the walls and never covers the player
                if (r.name.StartsWith("Forest"))
                    continue;
                // merged low clutter of the suburbs (fences, cars, beds): fading a whole 16 m chunk would look broken,
                // the tall things that can hide the player stay single and fade on their own
                if (r.name.StartsWith("Chunk "))
                    continue;
                // merged scenery (grass, terrain) spans the whole level: as a blocker it would hide everything it touches.
                // A marked set piece (a suburbs building) may be bigger: the church, school and supermarket walls must fade too.
                if ((b.size.x > MaxBlockerSize || b.size.z > MaxBlockerSize) && r.GetComponentInParent<FadeGroup>() == null)
                    continue;

                candidates.Add(r);
                Transform group = FadesWith(r);
                groupOf[r] = group;
                if (!members.TryGetValue(group, out List<Renderer> list))
                    members[group] = list = new List<Renderer>();
                list.Add(r);
            }
            FindCoverers();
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

            UpdateHeld();
            UpdateHouses(right);
            FadePeople();

            blocking.Clear();
            foreach (Renderer r in candidates)
            {
                // from outside a building only opens around the player (OcclusionFader.Houses)
                if (r != null && houseOf.TryGetValue(r, out House house) && (!house.PlayerInside || house.Aside))
                    continue;
                // a building the player stands in is handled by its cutaway alone
                if (r != null && r.enabled && (BlocksView(r, center, toCamera, right) || UnderRoof(r, target.position)) && (held.Count == 0 || !IsHeld(r)))
                    blocking.Add(groupOf[r]);
            }

            // what stands before the house he is in, a tree or a shed (OcclusionFader.Neighbours)
            blocking.UnionWith(coverers);

            foreach (Transform group in blocking)
            {
                if (group == null)
                    continue;
                if (!faded.TryGetValue(group, out Faded f))
                    faded[group] = f = Ghost(members[group]);
                f.lastBlocking = now;
                f.target = coverers.Contains(group) ? AsideOpacity : GhostOpacity;
            }

            release.Clear();
            foreach (var pair in faded)
            {
                Faded f = pair.Value;
                bool wanted = pair.Key != null && now - f.lastBlocking <= ReleaseDelay;
                f.opacity = Mathf.MoveTowards(f.opacity, wanted ? f.target : 1f, FadeSpeed * Time.unscaledDeltaTime);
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

                Material[] original = SolidMaterials(r);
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

        // What a renderer wears when nothing fades it.
        public Material[] SolidMaterials(Renderer r)
        {
            Material[] now = r.sharedMaterials;
            for (int i = 0; i < now.Length; i++)
                if (now[i] != null && solidOf.TryGetValue(now[i], out Material solid))
                    now[i] = solid;
            return now;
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
            solidOf[ghost] = source;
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

        // A roof always gives way while the player stands under it. The line to the camera can leave the house under the
        // eaves when the player is close to the wall on the camera side, and then the roof would stay.
        bool UnderRoof(Renderer r, Vector3 player)
        {
            if (!IsRoof(r.name))
                return false;
            if (partBounds.TryGetValue(r, out Bounds[] parts))
            {
                foreach (Bounds part in parts)
                    if (UnderBounds(part, player))
                        return true;
                return false;
            }

            return UnderBounds(r.bounds, player);
        }

        static bool UnderBounds(Bounds b, Vector3 player) =>
            player.x >= b.min.x && player.x <= b.max.x && player.z >= b.min.z && player.z <= b.max.z && player.y < b.max.y;

        bool BlocksView(Renderer r, Vector3 center, Vector3 toCamera, Vector3 right)
        {
            if (!partBounds.TryGetValue(r, out Bounds[] parts))
                return Blocks(r.bounds, center, toCamera, right);

            foreach (Bounds part in parts)
                if (Blocks(part, center, toCamera, right))
                    return true;
            return false;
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
