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
        BuildingUpgrades upgrades;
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
            PlacedObjectView view = PlacedObjectView.Create(transform, placed, definition, objectMaterial, font, LevelOf(definition.Id));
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

            font = Dustline.UI.GameFont.Legacy;
            layout = GameSession.Current.Layout;

            BuildGround();
            if (cameraController != null)
                cameraController.Configure(layout.Width, layout.Depth);

            layout.Changed += Sync;
            upgrades = GameSession.Current.Buildings;
            upgrades.Changed += Sync;
            Sync();
        }

        void OnDestroy()
        {
            if (layout != null)
                layout.Changed -= Sync;
            if (upgrades != null)
                upgrades.Changed -= Sync;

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

        // Only the upgradable buildings change their look, everything else stays at level 1.
        int LevelOf(string id) => BuildingLevels.IsUpgradable(id) ? GameSession.Current.Buildings.Level(id) : 1;

        // Makes the views match the layout: removes views of vanished objects, creates new ones, moves the rest.
        void Sync()
        {
            staleUids.Clear();
            foreach (int uid in views.Keys)
            {
                PlacedObject placed = layout.Find(uid);
                // an upgraded building gets its new look
                if (placed == null || views[uid].Level != LevelOf(placed.definitionId))
                    staleUids.Add(uid);
            }

            int reselect = 0;
            foreach (int uid in staleUids)
            {
                if (views[uid].IsSelected)
                    reselect = uid;
                // Destroy waits until the end of the frame: until then the old building must not be tapped any more
                views[uid].gameObject.SetActive(false);
                Destroy(views[uid].gameObject);
                views.Remove(uid);
            }

            foreach (PlacedObject placed in layout.Objects)
            {
                if (!views.TryGetValue(placed.uid, out PlacedObjectView view))
                {
                    if (!catalog.TryGetDefinition(placed.definitionId, out PlaceableDefinition definition))
                        continue;

                    view = PlacedObjectView.Create(transform, placed, definition, objectMaterial, font, LevelOf(placed.definitionId));
                    if (placed.uid == reselect)
                        view.SetSelected(true);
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

            // The plot itself: one painted picture of the whole camp ground (with lines on the cell borders while building).
            gridTexture = CreateGridTexture(true);
            flatTexture = CreateGridTexture(false);
            // CampPlot has the same soft clouds as the meadow around the plot, so the two join without an edge
            var painted = Resources.Load<Material>("Camp/CampPlot");
            plotInstance = new Material(painted != null ? painted : plotMaterial) { mainTexture = gridVisible ? gridTexture : flatTexture, mainTextureScale = new Vector2(layout.Width / (float)PictureCells, layout.Depth / (float)PictureCells) };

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

        // The picture covers PictureCells x PictureCells cells (1 cell = 1 m), the whole plot. It is painted by
        // tools/textures/camp_ground.py (Resources/Textures/BaseGround*.png), so nothing is generated at runtime.
        const int PictureCells = 32;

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
