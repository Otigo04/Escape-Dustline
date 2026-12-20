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

        // Anim_ parts (laundry, rotors, swing seats) are moved by SuburbsLife: a static batch would freeze them
        static bool Moves(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_"))
                    return true;
            return false;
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
