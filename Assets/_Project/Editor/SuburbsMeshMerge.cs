using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Folds the many small meshes of one kit piece (walls, windows, shutters, frames, a tree's trunk and crowns) into a
    // few renderers: one per group, with one submesh per material. Groups come from the caller, e.g. a house keeps its
    // roof and each wall side apart, so milestone 3 can still hide them one by one. COL_ boxes, empties and moving parts
    // (Anim_*) stay as they are. All colors go into the one palette material (SuburbsPalette).
    public static class SuburbsMeshMerge
    {
        public const string MeshAsset = "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsPieces.asset";

        static Dustline.Raid.SuburbsMeshStore container;

        public static void Begin()
        {
            container = SuburbsAssetStore.Create(MeshAsset);
            SuburbsPalette.Begin();
        }

        public static void Store(Mesh mesh) => SuburbsAssetStore.Add(container, mesh);

        public static void End()
        {
            SuburbsPalette.End();
            AssetDatabase.SaveAssets();
        }

        // groupOf returns the group for a renderer, or null to leave it alone
        public static void Merge(GameObject piece, Func<Renderer, string> groupOf, bool castShadows = true)
        {
            if (PrefabUtility.IsPartOfPrefabInstance(piece))
                PrefabUtility.UnpackPrefabInstance(piece, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            var groups = new Dictionary<string, Dictionary<Material, List<CombineInstance>>>();
            Matrix4x4 toPiece = piece.transform.worldToLocalMatrix;

            foreach (MeshRenderer renderer in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.enabled || renderer.name.StartsWith("COL_") || IsAnimated(renderer.transform))
                    continue;
                var filter = renderer.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null)
                    continue;
                string group = groupOf(renderer);
                if (group == null)
                    continue;

                if (!groups.TryGetValue(group, out var byMaterial))
                    groups[group] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                Mesh mesh = filter.sharedMesh;
                Material[] own = renderer.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    Material source = own[Mathf.Min(sub, own.Length - 1)];
                    if (!byMaterial.TryGetValue(source, out var list))
                        byMaterial[source] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = toPiece * renderer.localToWorldMatrix });
                }

                UnityEngine.Object.DestroyImmediate(renderer);
                UnityEngine.Object.DestroyImmediate(filter);
            }

            foreach (var group in groups.OrderBy(g => g.Key))
            {
                Mesh merged = SuburbsPalette.Flatten($"{piece.name} {group.Key}", group.Value);
                Store(merged);

                var go = new GameObject(group.Key);
                go.transform.SetParent(piece.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = merged;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = SuburbsPalette.Material;
                renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            }

            Prune(piece.transform);
        }

        // A house or landmark: roof, the four wall sides with what hangs on them, and the inside.
        public static Func<Renderer, string> BuildingGroups(Vector3 center, float yaw, Vector2 size)
        {
            float hx = size.x * 0.5f, hz = size.y * 0.5f;
            return r =>
            {
                string n = r.name;
                if (n.StartsWith("Deco_Roof") || n.StartsWith("Deco_Gable"))
                    return "Deco_Roof";
                Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) * (r.bounds.center - center);
                bool inRoom = Mathf.Abs(local.x) < hx - 0.6f && Mathf.Abs(local.z) < hz - 0.6f;
                if (inRoom && !n.StartsWith("Floor") && r.bounds.max.y - center.y > Dustline.Raid.CutawayMath.RoomMaxHeight)
                    return "Deco_Roof";
                // furniture right at a wall stays when the camera takes the wall away, one still bumps into it
                if (n.StartsWith("Floor") || n.StartsWith("Room_") || inRoom)
                    return "Inside";
                if (Mathf.Abs(local.z) / hz >= Mathf.Abs(local.x) / hx)
                    return local.z > 0f ? "Wall_Front" : "Wall_Back";
                return local.x > 0f ? "Wall_Right" : "Wall_Left";
            };
        }

        static bool IsAnimated(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_") || t.name.StartsWith("Glow_"))
                    return true;
            return false;
        }

        // drops children that hold nothing any more (no renderer, collider or mark)
        static void Prune(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Reverse())
            {
                if (t == root || t.childCount > 0)
                    continue;
                if (t.GetComponents<Component>().Length == 1 && !IsMark(t.name))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }

        static bool IsMark(string name) => name.StartsWith("Light") || name.StartsWith("Anim_") || name == "Door" || name.StartsWith("Chimney") || name.StartsWith("Wing_");
    }
}
