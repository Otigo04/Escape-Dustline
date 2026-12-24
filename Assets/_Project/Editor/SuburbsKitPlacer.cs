using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts one piece of the Suburbs kit into the scene. The FBX root carries the Blender axis turn, so the yaw is put in
    // front of it. COL_ boxes become box colliders (walls, cars, trunks block walking and bullets), lose their mesh and
    // are never walkable. Without the model the piece stands in as a plain box of its catalog size.
    public static class SuburbsKitPlacer
    {
        public static GameObject TryPlace(string model, Vector3 position, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(model));
            if (prefab == null)
                return null;

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene);
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);

            // a piece of the shared life FBX: keep only the child of that name, where it stands in the world
            if (SuburbsKit.IsLifeProp(model))
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                Transform piece = instance.transform.Find(model);
                if (piece == null)
                {
                    Debug.LogWarning($"{model} is missing in {SuburbsKit.PathOf(model)}");
                    Object.DestroyImmediate(instance);
                    return null;
                }

                piece.SetParent(parent, true);
                Object.DestroyImmediate(instance);
                instance = piece.gameObject;
            }

            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("COL_"))
                {
                    // added while the mesh is still there, so the box takes its size
                    if (t.GetComponent<BoxCollider>() == null)
                        t.gameObject.AddComponent<BoxCollider>();
                    var renderer = t.GetComponent<MeshRenderer>();
                    if (renderer != null)
                        renderer.enabled = false;
                    SuburbsGeometry.NotWalkable(t.gameObject);
                }
                else if (!Moves(t))
                {
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
                }
            }

            return instance;
        }

        // Opens what the models leave shut inside. The church tower stands in a corner of the nave and is hidden with the
        // roof while the player is inside: its collider starts above his head, or he runs into nothing.
        public static void MakeRoom(GameObject building, string model, float yaw)
        {
            if (model == "Church")
            {
                foreach (BoxCollider box in building.GetComponentsInChildren<BoxCollider>(true))
                    if (box.name.StartsWith("COL_Tower"))
                        RaiseBottom(box, 3f);
            }
        }

        // cuts the lower end off an upright box; its own axes may be turned (Blender)
        static void RaiseBottom(BoxCollider box, float height)
        {
            Vector3 up = box.transform.InverseTransformVector(Vector3.up), size = box.size, center = box.center;
            int axis = Mathf.Abs(up.x) > Mathf.Abs(up.y) ? (Mathf.Abs(up.x) > Mathf.Abs(up.z) ? 0 : 2) : (Mathf.Abs(up.y) > Mathf.Abs(up.z) ? 1 : 2);
            float bottom = box.transform.TransformPoint(center).y - size[axis] / Mathf.Abs(up[axis]) * 0.5f;
            float cut = height - bottom;
            if (cut <= 0f)
                return;
            size[axis] -= cut * Mathf.Abs(up[axis]);
            center[axis] += cut * up[axis] * 0.5f;
            box.size = size;
            box.center = center;
        }

        // Anim_ parts (laundry, rotors, swing seats) are moved by SuburbsLife: a static batch would freeze them
        static bool Moves(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_"))
                    return true;
            return false;
        }

        // Draws the piece of a fence out along its width, collider and all (FenceRun). The axes of the model may be turned
        // (Blender), so the one that lies along the fence is looked for.
        public static void Stretch(GameObject placed, in PropSpot spot)
        {
            if (placed == null || Mathf.Abs(spot.Stretch - 1f) < 0.0005f)
                return;
            Vector3 along = Quaternion.Inverse(placed.transform.rotation) * (Quaternion.Euler(0f, spot.Yaw, 0f) * Vector3.right), scale = placed.transform.localScale;
            int axis = Mathf.Abs(along.x) > 0.7f ? 0 : Mathf.Abs(along.y) > 0.7f ? 1 : 2;
            scale[axis] *= spot.Stretch;
            placed.transform.localScale = scale;
        }

        // a prop, or its stand-in box when the model is missing
        public static GameObject PlaceProp(string piece, Vector3 position, float yaw, Transform parent)
        {
            GameObject placed = TryPlace(piece, position, yaw, parent);
            if (placed != null)
                return placed;

            SuburbsKit.Piece info = SuburbsKit.Props[piece];
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = piece + " (greybox)";
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(position + Vector3.up * info.Size.y * 0.5f, Quaternion.Euler(0f, yaw, 0f));
            box.transform.localScale = info.Size;
            box.GetComponent<Renderer>().sharedMaterial = StandIn(piece);
            if (info.Solid)
                SuburbsGeometry.NotWalkable(box);
            else
                Object.DestroyImmediate(box.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.BatchingStatic);
            return box;
        }

        static Material StandIn(string piece)
        {
            if (piece.StartsWith("Tree") || piece == "Bush" || piece == "Hedge")
                return SuburbsGeometry.Material("Greybox_Green", new Color(0.3f, 0.45f, 0.25f));
            if (piece.StartsWith("Car") || piece.StartsWith("Wreck"))
                return SuburbsGeometry.Material("Greybox_Car", new Color(0.55f, 0.3f, 0.25f));
            return SuburbsGeometry.Material("Greybox_Prop", new Color(0.5f, 0.42f, 0.32f));
        }
    }
}
