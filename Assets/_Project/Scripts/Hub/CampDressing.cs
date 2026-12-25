using System.Collections.Generic;
using UnityEngine;

namespace Dustline.Hub
{
    // The three quarters of the camp in the scene: their painted ground, and the dressing that nobody has to build (fire
    // place, workshop, map table, lamps). What stands where is written in CampQuarters, what gives way to buildings is
    // decided by CampDressingPlan; this class only shows it. The model Resources/Camp/Camp_Dressing is a kit with every
    // piece once.
    //
    // Each quarter hangs on its own root at its anchor, so moving a quarter only moves the root.
    public class CampDressing
    {
        public const string Resource = "Camp/Camp_Dressing";
        public const string GroundMaterial = "Camp/CampQuarter";
        public const string GroundTexture = "Camp/CampQuarters";
        // above the paths (CampPathShape), which run up to a quarter and end under its paving
        const float GroundHeight = 0.028f;
        // the cell lines of the build mode show through
        const float BuildModeAlpha = 0.62f;
        const float Shadowless = 0.3f;

        class View
        {
            public CampQuarters.Quarter Quarter;
            public Transform Root;
            public GameObject Merged;
            public MeshRenderer Ground;
            public GameObject Label;
            // like Entries of the plan, only this quarter
            public readonly List<GameObject> Colliders = new List<GameObject>();
            public readonly List<bool> Shown = new List<bool>();
            // how far a piece stands aside of its own place
            public readonly List<Vector2Int> Shifts = new List<Vector2Int>();
        }

        readonly List<View> views = new List<View>();
        readonly Dictionary<string, Transform> kit = new Dictionary<string, Transform>();
        readonly List<RectInt> blocked = new List<RectInt>();
        readonly CampQuarterPlaces places;
        readonly Material material;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        bool buildMode;
        // what the player has done so far: story flags and trophies brought home. Set before Apply.
        ICollection<string> flags;
        IReadOnlyCollection<string> trophies;
        bool wallChanged;

        public CampDressingPlan Plan { get; private set; }

        // The cells the visible solid pieces stand on, for the paths and the settlers.
        public IReadOnlyList<RectInt> Blocked => blocked;

        // The points of the quarters the main ways lead to.
        public List<Vector2> Hubs
        {
            get
            {
                var hubs = new List<Vector2>();
                foreach (CampQuarters.Quarter quarter in CampQuarters.All)
                    hubs.Add(places.At(quarter.Id) + quarter.Hub);
                return hubs;
            }
        }

        public int RendererCount
        {
            get
            {
                int count = 0;
                foreach (View view in views)
                    count += (view.Ground != null ? 1 : 0) + (view.Merged != null ? CampMerge.CountRenderers(view.Merged.transform) : 0);
                return count;
            }
        }

        public CampDressing(Transform parent, GameObject model, CampQuarterPlaces places, Font font = null)
        {
            this.places = places;
            GameObject source = Object.Instantiate(model, parent);
            source.name = "Pieces";
            source.transform.SetPositionAndRotation(Vector3.zero, model.transform.rotation);
            source.SetActive(false);
            foreach (Transform t in source.transform)
                if (t.name.StartsWith("Piece_", System.StringComparison.Ordinal))
                    kit[t.name.Substring("Piece_".Length)] = t;

            var painted = Resources.Load<Material>(GroundMaterial);
            var texture = Resources.Load<Texture2D>(GroundTexture);
            if (painted != null && texture != null)
            {
                material = new Material(painted);
                material.SetTexture("_BaseMap", texture);
            }

            foreach (CampQuarters.Quarter quarter in CampQuarters.All)
            {
                var view = new View { Quarter = quarter, Root = new GameObject("Quarter " + quarter.Name).transform };
                view.Root.SetParent(parent, false);
                view.Root.position = Position(places.At(quarter.Id));
                foreach (CampQuarters.Piece piece in quarter.Pieces)
                {
                    view.Colliders.Add(piece.Solid ? BuildCollider(view.Root, piece) : null);
                    view.Shown.Add(false);
                    view.Shifts.Add(Vector2Int.zero);
                }
                if (material != null)
                    view.Ground = BuildGround(view.Root, quarter);
                if (font != null)
                    view.Label = BuildLabel(view.Root, quarter, font);
                views.Add(view);
            }
        }

        public void Destroy()
        {
            foreach (View view in views)
                if (view.Ground != null)
                    Dispose(view.Ground.GetComponent<MeshFilter>().sharedMesh);
            if (material != null)
                Dispose(material);
        }

        static Vector3 Position(Vector2Int anchor) => new Vector3(anchor.x, 0f, anchor.y);

        // Where the quarter is shown right now, also while it is dragged.
        public Vector3 RootOf(QuarterId id) => views[(int)id].Root.position;

        public void Remember(ICollection<string> storyFlags, IReadOnlyCollection<string> trophiesHome)
        {
            flags = storyFlags;
            trophies = trophiesHome;
            wallChanged = true;
        }

        // Moves aside what stands in the way of the buildings and puts back the rest, with the quarters at their places.
        public void Apply(IReadOnlyList<Rect> taken)
        {
            Plan = new CampDressingPlan(places, flags);
            Plan.Apply(taken);
            blocked.Clear();
            Plan.Blocked(blocked);

            int entry = 0;
            foreach (View view in views)
            {
                view.Root.position = Position(places.At(view.Quarter.Id));
                bool changed = view.Merged == null || wallChanged && view.Quarter.Id == QuarterId.Market;
                for (int i = 0; i < view.Shown.Count; i++, entry++)
                {
                    bool visible = Plan.Entries[entry].Visible;
                    Vector2Int shift = Plan.Entries[entry].Shift;
                    changed |= visible != view.Shown[i] || shift != view.Shifts[i];
                    view.Shown[i] = visible;
                    view.Shifts[i] = shift;
                }
                if (changed)
                    Rebuild(view);
            }
            wallChanged = false;
        }

        public bool Blocks(Vector2Int cell)
        {
            foreach (RectInt rect in blocked)
                if (rect.Contains(cell))
                    return true;
            return false;
        }

        // ----- Build mode -----

        // Names above the quarters, and grounds the cell lines can be seen through.
        public void SetBuildMode(bool on)
        {
            buildMode = on;
            foreach (View view in views)
            {
                if (view.Label != null)
                    view.Label.SetActive(on);
                Tint(view, Color.white);
            }
        }

        // Shows a quarter at another place while the player drags it. Nothing else changes until it is dropped.
        public void Preview(QuarterId id, Vector2Int anchor, bool fits)
        {
            View view = views[(int)id];
            view.Root.position = Position(anchor);
            Tint(view, fits ? new Color(0.72f, 1f, 0.62f) : new Color(1f, 0.45f, 0.38f));
        }

        // Selected or not, back at its place.
        public void EndPreview(QuarterId id, bool selected)
        {
            View view = views[(int)id];
            view.Root.position = Position(places.At(id));
            Tint(view, selected ? new Color(1f, 0.95f, 0.6f) : Color.white);
        }

        // For the labels, which face the camera.
        public void FaceCamera(Quaternion rotation)
        {
            foreach (View view in views)
                if (view.Label != null && view.Label.activeSelf)
                    view.Label.transform.rotation = rotation;
        }

        void Tint(View view, Color color)
        {
            if (view.Ground == null)
                return;
            color.a = buildMode ? BuildModeAlpha : 1f;
            block.SetColor("_BaseColor", color);
            view.Ground.SetPropertyBlock(color == Color.white ? null : block);
        }

        // ----- Meshes -----

        // The visible pieces of a quarter as a few meshes: the parts are copied and merged like a building.
        void Rebuild(View view)
        {
            if (view.Merged != null)
            {
                view.Merged.SetActive(false);
                Dispose(view.Merged);
            }

            view.Merged = new GameObject("Dressing");
            view.Merged.transform.SetParent(view.Root, false);
            Transform low = Child(view, "Copies"), roofs = Child(view, "Roofs");
            for (int i = 0; i < view.Shown.Count; i++)
            {
                CampQuarters.Piece piece = view.Quarter.Pieces[i];
                Vector2 at = piece.At + view.Shifts[i];
                if (view.Colliders[i] != null)
                {
                    view.Colliders[i].transform.localPosition = new Vector3(at.x, 0f, at.y);
                    view.Colliders[i].SetActive(view.Shown[i]);
                }
                if (!view.Shown[i] || !kit.TryGetValue(piece.Model, out Transform source))
                    continue;

                Transform copy = Object.Instantiate(source, piece.Roof ? roofs : low);
                copy.SetPositionAndRotation(view.Root.position + new Vector3(at.x, 0f, at.y), Quaternion.Euler(0f, piece.Yaw, 0f) * source.rotation);
                if (piece.Model == TrophyWall.Piece)
                    HangTrophies(copy);
            }

            // one chunk for the whole quarter: it is about as large as the screen
            CampMerge.Options options = CampMerge.Options.Building;
            options.NoShadowHeight = Shadowless;
            options.NeverFades = true;
            // Small things never fade: a whole quarter of them would turn into ghosts because of one lamp. The
            // OcclusionFader leaves everything alone that is called ground.
            foreach (MeshRenderer renderer in CampMerge.Merge(low, view.Merged.transform, options).Created)
                renderer.name = "Ground " + renderer.name;
            Dispose(low.gameObject);

            CampMerge.Merge(roofs, roofs, CampMerge.Options.Building);
            roofs.gameObject.AddComponent<Dustline.CameraRig.FadeGroup>();
        }

        // Leaves either the trophy or its chalk outline on every hook.
        void HangTrophies(Transform wall)
        {
            for (int i = wall.childCount - 1; i >= 0; i--)
            {
                Transform part = wall.GetChild(i);
                if (TrophyWall.Shows(part.name, trophies))
                    continue;
                part.SetParent(null, false);
                Dispose(part.gameObject);
            }
        }

        static Transform Child(View view, string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(view.Merged.transform, false);
            return t;
        }

        MeshRenderer BuildGround(Transform root, CampQuarters.Quarter quarter)
        {
            Rect g = quarter.Ground, uv = quarter.Uv;
            var mesh = new Mesh { name = "Ground " + quarter.Name };
            mesh.vertices = new[] { new Vector3(g.xMin, 0f, g.yMin), new Vector3(g.xMin, 0f, g.yMax), new Vector3(g.xMax, 0f, g.yMax), new Vector3(g.xMax, 0f, g.yMin) };
            mesh.uv = new[] { new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMin, uv.yMax), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMax, uv.yMin) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();

            var go = new GameObject("Ground");
            go.transform.SetParent(root, false);
            // a hair apart, where two quarters run into each other
            go.transform.localPosition = new Vector3(0f, GroundHeight + 0.002f * (int)quarter.Id, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = (int)quarter.Id - CampQuarters.All.Length;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return renderer;
        }

        static GameObject BuildLabel(Transform root, CampQuarters.Quarter quarter, Font font)
        {
            var label = new GameObject("Label");
            label.transform.SetParent(root, false);
            label.transform.localPosition = new Vector3(0f, 0.6f, -1.2f);
            CampSigns.AddText(label.transform, quarter.Name.ToUpperInvariant(), font, 0.11f, Color.Lerp(quarter.Color, Color.white, 0.55f));
            label.SetActive(false);
            return label;
        }

        GameObject BuildCollider(Transform root, CampQuarters.Piece piece)
        {
            // the box turns with the piece
            Rect size = CampQuarters.SizeOf(piece.Model);
            float height = kit.TryGetValue(piece.Model, out Transform source) ? BoundsAt(source).max.y : 1f;
            var go = new GameObject("Collider " + piece.Model);
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(piece.At.x, 0f, piece.At.y);
            go.transform.localRotation = Quaternion.Euler(0f, piece.Yaw, 0f);
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(size.center.x, height * 0.5f, size.center.y);
            box.size = new Vector3(size.width, height, size.height);
            if (piece.Model == TrophyWall.Piece)
            {
                // read from the front
                var stand = new GameObject("Interact").transform;
                stand.SetParent(go.transform, false);
                stand.localPosition = new Vector3(0f, 0f, size.yMin - 0.6f);
                HubInteractable.Attach(go, HubPlace.Trophies, stand).SignOffset = new Vector3(0f, height + 0.1f, 0f);
            }
            return go;
        }

        // Size of a model around its own origin, to compare the table in CampQuarters with the FBX.
        public bool TryMeasure(string pieceModel, out Bounds bounds)
        {
            bool known = kit.TryGetValue(pieceModel, out Transform source);
            bounds = known ? BoundsAt(source) : default;
            return known;
        }

        static Bounds BoundsAt(Transform source) => BoundsOf(source, Matrix4x4.Translate(-source.position));

        // Box of all meshes below t in the given space. Worked out from the meshes: the source is switched off, and a
        // renderer that never was active has no bounds yet.
        static Bounds BoundsOf(Transform t, Matrix4x4 space)
        {
            var bounds = new Bounds();
            bool first = true;
            foreach (MeshFilter filter in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;

                Matrix4x4 matrix = space * filter.transform.localToWorldMatrix;
                Bounds mesh = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? mesh.min.x : mesh.max.x, (i & 2) == 0 ? mesh.min.y : mesh.max.y, (i & 4) == 0 ? mesh.min.z : mesh.max.z);
                    Vector3 p = matrix.MultiplyPoint3x4(corner);
                    if (first)
                        bounds = new Bounds(p, Vector3.zero);
                    else
                        bounds.Encapsulate(p);
                    first = false;
                }
            }

            return bounds;
        }

        static void Dispose(Object target)
        {
            if (Application.isPlaying)
                Object.Destroy(target);
            else
                Object.DestroyImmediate(target);
        }
    }
}
