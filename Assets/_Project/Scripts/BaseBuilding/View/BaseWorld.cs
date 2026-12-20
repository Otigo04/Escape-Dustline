using System.Collections.Generic;
using Dustline.Save;
using UnityEngine;

namespace Dustline.BaseBuilding.View
{
    // Builds the 3D base from the saved layout: the plot with its grid and one view per placed object.
    // Follows the layout, so every change (placing, moving, rotating, storing) shows up by itself.
    public class BaseWorld : MonoBehaviour
    {
        [SerializeField] Material objectMaterial;
        [SerializeField] Material plotMaterial;
        [SerializeField] Material surroundingMaterial;
        [SerializeField] BaseCameraController cameraController;

        readonly Dictionary<int, PlacedObjectView> views = new Dictionary<int, PlacedObjectView>();
        readonly List<int> staleUids = new List<int>();

        PlaceableCatalog catalog;
        BaseLayout layout;
        Font font;
        Texture2D gridTexture;
        Texture2D flatTexture;
        bool gridVisible;
        bool labelsVisible;
        Material plotInstance;

        public BaseLayout Layout => layout;

        // The grid and the object names are building aids; the walkable hub hides them.
        public void SetBuildAidsVisible(bool visible)
        {
            gridVisible = visible;
            labelsVisible = visible;
            if (plotInstance != null)
                plotInstance.mainTexture = visible ? gridTexture : flatTexture;

            foreach (PlacedObjectView view in views.Values)
                view.SetLabelVisible(visible);
        }

        public PlacedObjectView GetView(int uid) => views.TryGetValue(uid, out PlacedObjectView view) ? view : null;

        // A view that is not part of the layout, for showing where something new would go.
        public PlacedObjectView CreateGhost(PlaceableDefinition definition)
        {
            var placed = new PlacedObject { uid = -1, definitionId = definition.Id };
            PlacedObjectView view = PlacedObjectView.Create(transform, placed, definition, objectMaterial, font);
            view.SetLabelVisible(true);
            return view;
        }

        // Puts every view back on its layout position, for example after a preview was dropped.
        public void Resync() => Sync();

        void Start()
        {
            catalog = Resources.Load<PlaceableCatalog>("PlaceableCatalog");
            if (catalog == null)
            {
                Debug.LogError("Resources/PlaceableCatalog is missing, the base cannot be shown.", this);
                enabled = false;
                return;
            }

            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            layout = GameSession.Current.Layout;

            BuildGround();
            if (cameraController != null)
                cameraController.Configure(layout.Width, layout.Depth);

            layout.Changed += Sync;
            Sync();
        }

        void OnDestroy()
        {
            if (layout != null)
                layout.Changed -= Sync;

            // the ground textures are project assets (Resources); only a generated fallback belongs to this object
            DestroyIfGenerated(gridTexture);
            DestroyIfGenerated(flatTexture);
            if (plotInstance != null)
                Destroy(plotInstance);
        }

        static void DestroyIfGenerated(Texture2D texture)
        {
            if (texture != null && texture.name.EndsWith("(fallback)"))
                Destroy(texture);
        }

        void LateUpdate()
        {
            if (cameraController == null)
                return;

            Quaternion rotation = cameraController.transform.rotation;
            foreach (PlacedObjectView view in views.Values)
                view.FaceCamera(rotation);
        }

        // Makes the views match the layout: removes views of vanished objects, creates new ones, moves the rest.
        void Sync()
        {
            staleUids.Clear();
            foreach (int uid in views.Keys)
                if (layout.Find(uid) == null)
                    staleUids.Add(uid);

            foreach (int uid in staleUids)
            {
                Destroy(views[uid].gameObject);
                views.Remove(uid);
            }

            foreach (PlacedObject placed in layout.Objects)
            {
                if (!views.TryGetValue(placed.uid, out PlacedObjectView view))
                {
                    if (!catalog.TryGetDefinition(placed.definitionId, out PlaceableDefinition definition))
                        continue;

                    view = PlacedObjectView.Create(transform, placed, definition, objectMaterial, font);
                    view.SetLabelVisible(labelsVisible);
                    views[placed.uid] = view;
                }

                view.Apply(layout.GetBounds(placed), placed.rotation);
            }
        }

        void BuildGround()
        {
            // Large dark ground around the plot so the camera never looks into the void (the modelled scenery replaces it).
            if (!BaseEnvironment.Exists())
                CreateQuad("Surroundings", surroundingMaterial, new Vector3(layout.Width * 0.5f, -0.02f, layout.Depth * 0.5f), 160f, 160f);

            // The plot itself: one repeating texture with a border line, so every cell shows as a square.
            gridTexture = CreateGridTexture(true);
            flatTexture = CreateGridTexture(false);
            plotInstance = new Material(plotMaterial) { mainTexture = gridVisible ? gridTexture : flatTexture, mainTextureScale = new Vector2(layout.Width / (float)TileCells, layout.Depth / (float)TileCells) };

            // Something to stand on: the walking player and the characters need a collider.
            var ground = new GameObject("Ground Collider");
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(layout.Width * 0.5f, -0.5f, layout.Depth * 0.5f);
            ground.AddComponent<BoxCollider>().size = new Vector3(160f, 1f, 160f);
            CreateQuad("Plot", plotInstance, new Vector3(layout.Width * 0.5f, 0f, layout.Depth * 0.5f), layout.Width, layout.Depth);
        }

        void CreateQuad(string quadName, Material material, Vector3 center, float width, float depth)
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = quadName;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.position = center;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(width, depth, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // flat ground: nothing to cast
        }

        // One tile covers TileCells x TileCells cells (1 cell = 1 m). The earth textures are baked in the editor
        // (Dustline > Build Base Ground Textures, Resources/Textures/BaseGround*.png), so nothing is generated at runtime.
        const int TileCells = 8;

        static Texture2D CreateGridTexture(bool withLines)
        {
            var texture = Resources.Load<Texture2D>(withLines ? "Textures/BaseGround_Grid" : "Textures/BaseGround_Flat");
            if (texture != null)
                return texture;

            // fallback when the baked textures are missing: one flat earth color
            var fallback = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Base Ground (fallback)", wrapMode = TextureWrapMode.Repeat };
            fallback.SetPixels(new[] { new Color(0.62f, 0.48f, 0.33f), new Color(0.62f, 0.48f, 0.33f), new Color(0.62f, 0.48f, 0.33f), new Color(0.62f, 0.48f, 0.33f) });
            fallback.Apply(false);
            return fallback;
        }
    }
}
