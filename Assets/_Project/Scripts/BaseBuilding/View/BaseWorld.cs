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

            if (gridTexture != null)
                Destroy(gridTexture);
            if (flatTexture != null)
                Destroy(flatTexture);
            if (plotInstance != null)
                Destroy(plotInstance);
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
            // Large dark ground around the plot so the camera never looks into the void.
            CreateQuad("Surroundings", surroundingMaterial, new Vector3(layout.Width * 0.5f, -0.02f, layout.Depth * 0.5f), 160f, 160f);

            // The plot itself: one repeating texture with a border line, so every cell shows as a square.
            gridTexture = CreateGridTexture(true);
            flatTexture = CreateGridTexture(false);
            plotInstance = new Material(plotMaterial) { mainTexture = gridVisible ? gridTexture : flatTexture, mainTextureScale = new Vector2(layout.Width, layout.Depth) };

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
            quad.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Texture2D CreateGridTexture(bool withLines)
        {
            const int size = 64;
            const int line = 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "Base Grid",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };

            var fill = new Color(0.78f, 0.74f, 0.64f);
            var border = new Color(0.66f, 0.62f, 0.53f);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool onLine = withLines && (x < line || y < line);
                    pixels[y * size + x] = onLine ? border : fill;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true);
            return texture;
        }
    }
}
