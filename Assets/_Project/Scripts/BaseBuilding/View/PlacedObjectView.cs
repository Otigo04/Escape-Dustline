using UnityEngine;

namespace Dustline.BaseBuilding.View
{
    // The 3D stand-in of one placed object: a box in the definition's color with its name above it.
    // Replaced by real models later. The root sits at the center of the footprint on the ground.
    public class PlacedObjectView : MonoBehaviour
    {
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Transform box;
        TextMesh label;
        float labelHeight;

        public int Uid { get; private set; }
        public PlaceableDefinition Definition { get; private set; }

        public static PlacedObjectView Create(Transform parent, PlacedObject placed, PlaceableDefinition definition, Material material, Font font)
        {
            var root = new GameObject($"{definition.DisplayName} #{placed.uid}");
            root.transform.SetParent(parent, false);
            var view = root.AddComponent<PlacedObjectView>();
            view.Build(placed.uid, definition, material, font);
            return view;
        }

        void Build(int uid, PlaceableDefinition definition, Material material, Font font)
        {
            Uid = uid;
            Definition = definition;

            // The box keeps its collider, so the placement tool can pick it later.
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "Box";
            box = cube.transform;
            box.SetParent(transform, false);
            box.localScale = new Vector3(definition.Width, definition.Height, definition.Depth);
            box.localPosition = new Vector3(0f, definition.Height * 0.5f, 0f);

            var renderer = cube.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, definition.Color);
            renderer.SetPropertyBlock(block);

            labelHeight = definition.Height + 0.6f;
            var labelObject = new GameObject("Label");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = new Vector3(0f, labelHeight, 0f);
            label = labelObject.AddComponent<TextMesh>();
            label.text = definition.DisplayName;
            label.font = font;
            label.fontSize = 64;
            label.characterSize = 0.12f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            labelObject.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        // Puts the view on the footprint and turns it by the quarter turns.
        public void Apply(RectInt bounds, int rotation)
        {
            transform.position = new Vector3(bounds.x + bounds.width * 0.5f, 0f, bounds.y + bounds.height * 0.5f);
            transform.rotation = Quaternion.Euler(0f, BaseLayout.NormalizeRotation(rotation) * 90f, 0f);
        }

        // The label always faces the camera and stays upright, whatever the object's rotation.
        public void FaceCamera(Quaternion cameraRotation)
        {
            if (label != null)
                label.transform.rotation = cameraRotation;
        }
    }
}
