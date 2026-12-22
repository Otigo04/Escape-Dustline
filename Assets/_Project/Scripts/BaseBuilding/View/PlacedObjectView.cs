using UnityEngine;

namespace Dustline.BaseBuilding.View
{
    // The 3D look of one placed object: the definition's model (Blender FBX), or a colored box if it has none,
    // with its name above it. The root sits at the center of the footprint on the ground.
    // Parts of the model named Floor, Wall_* and Prop_* get colliders (walk-around and picking); Deco_* are visual only.
    // It can show a selection frame and a placement preview (green = fits, red = does not fit).
    public class PlacedObjectView : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        // flags and chimneys do not push the picture sign out of sight
        const float HighestSign = 3.6f;

        public static readonly Color SelectedColor = new Color(1f, 0.85f, 0.3f);
        public static readonly Color ValidColor = new Color(0.35f, 0.9f, 0.45f);
        public static readonly Color InvalidColor = new Color(0.95f, 0.3f, 0.3f);

        Transform box;
        Renderer[] modelRenderers;
        Color[] modelColors;
        TextMesh label;
        Renderer boxRenderer;
        Material material;
        GameObject frame;
        Renderer[] frameRenderers;
        MaterialPropertyBlock frameBlock;
        bool previewing;

        public int Uid { get; private set; }
        public PlaceableDefinition Definition { get; private set; }
        // The upgrade level the model shows (BuildingLook).
        public int Level { get; private set; }
        public bool IsSelected { get; private set; }

        public static PlacedObjectView Create(Transform parent, PlacedObject placed, PlaceableDefinition definition, Material material, Font font, int level = 1)
        {
            var root = new GameObject($"{definition.DisplayName} #{placed.uid}");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<PlacedObjectView>();
            view.Build(placed.uid, definition, material, font, level);
            return view;
        }

        void Build(int uid, PlaceableDefinition definition, Material material, Font font, int level)
        {
            Uid = uid;
            Level = level;
            Definition = definition;
            this.material = material;

            float labelHeight = definition.Height;
            if (definition.Model != null)
            {
                labelHeight = BuildModel(definition);
            }
            else
            {
                // The box keeps its collider, so the placement tool can pick it with a ray.
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "Box";
                box = cube.transform;
                box.SetParent(transform, false);
                box.localScale = new Vector3(definition.Width, definition.Height, definition.Depth);
                box.localPosition = new Vector3(0f, definition.Height * 0.5f, 0f);

                boxRenderer = cube.GetComponent<MeshRenderer>();
                boxRenderer.sharedMaterial = material;
                SetBoxColor(definition.Color);
            }

            var labelObject = new GameObject("Label");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = new Vector3(0f, labelHeight + 0.6f, 0f);
            label = labelObject.AddComponent<TextMesh>();
            label.text = definition.DisplayName;
            label.font = font;
            label.fontSize = 128; // rasterized at double size, scaled down by characterSize: crisp when zoomed in
            label.characterSize = 0.0375f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            labelObject.GetComponent<MeshRenderer>().sharedMaterial = font.material;

            BuildFrame(definition);
            frame.SetActive(false);
        }

        // Instantiates the model, adds colliders and the interaction point. Returns the model's height.
        float BuildModel(PlaceableDefinition definition)
        {
            GameObject model = Instantiate(definition.Model, transform);
            model.name = "Model";
            BuildingLook.Show(model.transform, Level);

            float top = 0.5f;
            var renderers = new System.Collections.Generic.List<Renderer>();
            var colors = new System.Collections.Generic.List<Color>();
            Transform interact = null;

            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                if (part.name == "Interact")
                    interact = part;

                var meshFilter = part.GetComponent<MeshFilter>();
                var meshRenderer = part.GetComponent<MeshRenderer>();
                if (meshFilter == null || meshRenderer == null)
                    continue;

                renderers.Add(meshRenderer);
                Material shared = meshRenderer.sharedMaterial;
                colors.Add(shared != null && shared.HasProperty(BaseColorId) ? shared.GetColor(BaseColorId) : Color.white);
                top = Mathf.Max(top, meshRenderer.bounds.max.y);

                string n = part.name;
                if (n.StartsWith("Floor") || n.StartsWith("Wall") || n.StartsWith("Prop"))
                    part.gameObject.AddComponent<MeshCollider>().sharedMesh = meshFilter.sharedMesh;
            }

            // The model is a pile of small parts: one mesh per look instead, so a building costs a handful of draw calls.
            // Colliders and the interaction point stay on their parts. The tint (preview) works on the merged renderers.
            Dustline.Hub.CampMerge.Merge(model.transform, model.transform, Dustline.Hub.CampMerge.Options.Building);
            renderers.Clear();
            colors.Clear();
            foreach (MeshRenderer merged in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!merged.enabled)
                    continue;
                renderers.Add(merged);
                Material shared = merged.sharedMaterial;
                colors.Add(shared != null && shared.HasProperty(BaseColorId) ? shared.GetColor(BaseColorId) : Color.white);
            }

            modelRenderers = renderers.ToArray();
            modelColors = colors.ToArray();

            if (definition is BuildingDefinition)
            {
                Dustline.Hub.HubPlace place = Dustline.Hub.HubPlaceInfo.ForBuilding(definition.Id);
                if (place != Dustline.Hub.HubPlace.None)
                    Dustline.Hub.HubInteractable.Attach(gameObject, place, interact).SignOffset = new Vector3(0f, Mathf.Min(top, HighestSign) + 0.1f, 0f);
            }

            return top;
        }

        // Four thin bars around the footprint.
        void BuildFrame(PlaceableDefinition definition)
        {
            frame = new GameObject("Frame");
            frame.transform.SetParent(transform, false);

            float w = definition.Width;
            float d = definition.Depth;
            const float thickness = 0.16f;
            const float margin = 0.1f;
            const float height = 0.05f;

            frameRenderers = new Renderer[4];
            frameRenderers[0] = CreateBar(new Vector3(0f, height * 0.5f, -(d * 0.5f + margin)), new Vector3(w + 2f * margin + thickness, height, thickness));
            frameRenderers[1] = CreateBar(new Vector3(0f, height * 0.5f, d * 0.5f + margin), new Vector3(w + 2f * margin + thickness, height, thickness));
            frameRenderers[2] = CreateBar(new Vector3(-(w * 0.5f + margin), height * 0.5f, 0f), new Vector3(thickness, height, d + 2f * margin + thickness));
            frameRenderers[3] = CreateBar(new Vector3(w * 0.5f + margin, height * 0.5f, 0f), new Vector3(thickness, height, d + 2f * margin + thickness));
            frameBlock = new MaterialPropertyBlock();
        }

        Renderer CreateBar(Vector3 localPosition, Vector3 scale)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = "Bar";
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(frame.transform, false);
            bar.transform.localPosition = localPosition;
            bar.transform.localScale = scale;
            var renderer = bar.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        void SetFrameColor(Color color)
        {
            frameBlock.SetColor(BaseColorId, color);
            foreach (Renderer renderer in frameRenderers)
                renderer.SetPropertyBlock(frameBlock);
        }

        void SetBoxColor(Color color)
        {
            if (boxRenderer == null)
                return;

            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            boxRenderer.SetPropertyBlock(block);
        }

        // Tints the model toward a color (preview), or back to its own colors with a transparent color (alpha 0).
        void SetModelTint(Color tint)
        {
            if (modelRenderers == null)
                return;

            var block = new MaterialPropertyBlock();
            for (int i = 0; i < modelRenderers.Length; i++)
            {
                modelRenderers[i].GetPropertyBlock(block);
                block.SetColor(BaseColorId, tint.a <= 0f ? modelColors[i] : Color.Lerp(modelColors[i], tint, 0.45f));
                modelRenderers[i].SetPropertyBlock(block);
            }
        }

        // The name above the object is only useful while building.
        public void SetLabelVisible(bool visible)
        {
            if (label != null)
                label.gameObject.SetActive(visible);
        }

        // Puts the view on the footprint and turns it by the quarter turns.
        public void Apply(RectInt bounds, int rotation)
        {
            Vector2 center = PlacementMath.CenterOf(bounds);
            transform.position = new Vector3(center.x, 0f, center.y);
            transform.rotation = Quaternion.Euler(0f, BaseLayout.NormalizeRotation(rotation) * 90f, 0f);
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (previewing)
                return;

            frame.SetActive(selected);
            if (selected)
                SetFrameColor(SelectedColor);
        }

        // Shows the object at a trial position, tinted by whether it would fit there.
        public void ShowPreview(RectInt bounds, int rotation, bool fits)
        {
            previewing = true;
            Apply(bounds, rotation);
            frame.SetActive(true);
            SetFrameColor(fits ? ValidColor : InvalidColor);
            SetBoxColor(Color.Lerp(Definition.Color, fits ? ValidColor : InvalidColor, 0.45f));
            SetModelTint(fits ? ValidColor : InvalidColor);
        }

        // Ends the preview. The caller puts the view back on its real position (BaseWorld does that on its next sync).
        public void EndPreview()
        {
            previewing = false;
            SetBoxColor(Definition.Color);
            SetModelTint(Color.clear);
            frame.SetActive(IsSelected);
            if (IsSelected)
                SetFrameColor(SelectedColor);
        }

        // The label always faces the camera and stays upright, whatever the object's rotation.
        public void FaceCamera(Quaternion cameraRotation)
        {
            if (label != null)
                label.transform.rotation = cameraRotation;
        }
    }
}
