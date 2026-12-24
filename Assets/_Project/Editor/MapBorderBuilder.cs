using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Draws what lies around a map (MapBorder, MapBorders): the ground in pieces of one material each, the plants, rocks and
    // fences of the border kit (tools/blender/kit2/border.py) merged into patches with the palette of the map. Nothing of it
    // collides, the walls of the map do. Call it between SuburbsPalette.Begin and End. The meshes get an asset of their own.
    public static class MapBorderBuilder
    {
        const string Meshes = "Assets/_Project/Art/Models/Border/Generated/", Materials = "Assets/_Project/Art/Materials/Border/", RolePrefix = "Mat_Sub_Bo_";
        // a patch of plants and a piece of ground; so far from the edge things cast a shadow
        const float Patch = 22f, ShadowDepth = 8f;

        // the woods of before had assets of their own on two maps
        static readonly (string scene, string path)[] Old =
        {
            (Core.SceneNames.RaidSuburbs, "Assets/_Project/Art/Models/Suburbs/Generated/SuburbsForest.asset"), (Core.SceneNames.RaidTutorial, "Assets/_Project/Art/Models/Environment/TutorialEdge.asset"),
            (Core.SceneNames.RaidTutorial, "Assets/_Project/Art/Models/Environment/ForestChunks.asset"),
        };

        public static Transform Build(Transform level, string scene)
        {
            var root = new GameObject(MapBorder.Root).transform;
            root.SetParent(level, false);
            SuburbsMeshStore store = SuburbsAssetStore.Create(Meshes + scene + "_Border.asset");
            var made = new List<Object>();
            foreach (MapBorder.Course course in MapBorders.Of(scene))
            {
                LayGround(root, course, store);
                Plant(root, course, store, made);
            }
            foreach (Object thing in made)
                Object.DestroyImmediate(thing);
            foreach (var (before, path) in Old)
                if (before == scene && AssetDatabase.LoadMainAssetAtPath(path) != null)
                    AssetDatabase.DeleteAsset(path);
            return root;
        }

        // ----- ground -----

        static void LayGround(Transform root, MapBorder.Course course, SuburbsMeshStore store)
        {
            foreach (var layer in MapBorder.Ground(course))
            {
                var (texture, tint) = course.Grounds[layer.Key];
                Material material = GroundLook.Paint(Materials + course.Scene + course.Name + "_" + layer.Key + ".mat", texture, tint);
                var pieces = new Dictionary<(int, int), List<Vector3>>();
                List<Vector3> corners = layer.Value;
                for (int i = 0; i < corners.Count; i += 3)
                {
                    Vector3 a = corners[i], b = corners[i + 1], c = corners[i + 2], middle = (a + b + c) / 3f;
                    var key = CellOf(middle, Patch * 1.5f);
                    if (!pieces.TryGetValue(key, out List<Vector3> list))
                        pieces[key] = list = new List<Vector3>();
                    // it looks up, whatever way round the pieces were cut
                    bool up = Vector3.Cross(b - a, c - a).y > 0f;
                    list.Add(a);
                    list.Add(up ? b : c);
                    list.Add(up ? c : b);
                }

                foreach (var piece in pieces)
                {
                    var mesh = new Mesh { name = $"Ground Border {course.Name}{layer.Key} {piece.Key.Item1} {piece.Key.Item2}", indexFormat = IndexFormat.UInt32 };
                    mesh.SetVertices(piece.Value);
                    mesh.SetNormals(piece.Value.ConvertAll(p => MapBorder.NormalAt(course, new Vector2(p.x, p.z))));
                    mesh.SetTriangles(Enumerable.Range(0, piece.Value.Count).ToArray(), 0);
                    GroundLook.LayOut(mesh, Matrix4x4.identity);
                    MeshShrinker.Pack(mesh);
                    mesh.RecalculateBounds();
                    Show(root, mesh, material, ShadowCastingMode.Off, store);
                }
            }
        }

        // ----- what stands on it -----

        static void Plant(Transform root, MapBorder.Course course, SuburbsMeshStore store, List<Object> made)
        {
            var kit = new Dictionary<string, List<(Mesh mesh, int sub, Matrix4x4 local, Material material)>>();
            var paints = new Dictionary<string, Material>();
            var patches = new Dictionary<(int, int, bool), Dictionary<Material, List<CombineInstance>>>();
            foreach (MapBorder.Spot spot in MapBorder.Plant(course))
            {
                if (!kit.TryGetValue(spot.Piece, out var parts))
                    kit[spot.Piece] = parts = Load(spot.Piece, course, paints, made);
                Matrix4x4 place = Matrix4x4.TRS(spot.At, Quaternion.Euler(0f, spot.Yaw, 0f), Vector3.one * spot.Scale);
                (int x, int z) = CellOf(spot.At, Patch);
                bool near = course.Depth(new Vector2(spot.At.x, spot.At.z)) < ShadowDepth;
                if (!patches.TryGetValue((x, z, near), out var byMaterial))
                    patches[(x, z, near)] = byMaterial = new Dictionary<Material, List<CombineInstance>>();
                foreach (var (mesh, sub, local, material) in parts)
                {
                    if (!byMaterial.TryGetValue(material, out List<CombineInstance> list))
                        byMaterial[material] = list = new List<CombineInstance>();
                    list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = place * local });
                }
            }

            foreach (var patch in patches)
            {
                if (patch.Value.Count == 0)
                    continue;
                var (x, z, near) = patch.Key;
                // "Chunk" and "Forest": the camera never hides them (OcclusionFader)
                Mesh mesh = SuburbsPalette.Flatten($"{(near ? "Chunk Edge" : MapBorder.FarRow)} {course.Name}{x} {z}", patch.Value);
                Show(root, mesh, SuburbsPalette.Material, near ? ShadowCastingMode.On : ShadowCastingMode.Off, store);
            }
        }

        // the parts of a model, each with the color it has on this map
        static List<(Mesh, int, Matrix4x4, Material)> Load(string piece, MapBorder.Course course, Dictionary<string, Material> paints, List<Object> made)
        {
            var parts = new List<(Mesh, int, Matrix4x4, Material)>();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(MapBorderKit.Folder + "Border_" + piece + ".fbx");
            if (model == null)
            {
                Debug.LogError($"Map border: no model for {piece} in {MapBorderKit.Folder}");
                return parts;
            }
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Material[] own = filter.GetComponent<MeshRenderer>().sharedMaterials;
                Matrix4x4 local = Matrix4x4.Rotate(model.transform.rotation) * model.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                    parts.Add((filter.sharedMesh, sub, local, Colored(own[Mathf.Min(sub, own.Length - 1)])));
            }
            return parts;

            Material Colored(Material source)
            {
                string role = source.name.StartsWith(RolePrefix) ? source.name.Substring(RolePrefix.Length).Split('.')[0] : source.name;
                if (!course.Tints.TryGetValue(role, out int rgb))
                    return source;
                if (paints.TryGetValue(role, out Material paint))
                    return paint;
                paint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                paint.SetColor("_BaseColor", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                made.Add(paint);
                return paints[role] = paint;
            }
        }

        static (int, int) CellOf(Vector3 p, float size) => (Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size));

        static void Show(Transform root, Mesh mesh, Material material, ShadowCastingMode shadows, SuburbsMeshStore store)
        {
            SuburbsAssetStore.Add(store, mesh);
            var go = new GameObject(mesh.name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
        }
    }
}
