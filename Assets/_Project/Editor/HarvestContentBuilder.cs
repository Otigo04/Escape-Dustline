using System.Collections.Generic;
using System.IO;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts the crop clumps, the two materials and the machines of the events into Resources/HarvestContent.asset. The
    // clumps are baked into one mesh each, upright and in meters whatever the import settings say. Safe to run again,
    // also while models are missing: the game then shows plain shapes for them.
    public static class HarvestContentBuilder
    {
        const string Models = "Assets/_Project/Art/Models/Harvest/";
        const string Shaders = "Assets/_Project/Art/Shaders/";
        const string Target = "Assets/_Project/Resources/" + HarvestContent.ResourcePath + ".asset";

        [MenuItem("Dustline/Build Harvest Content")]
        public static void Build()
        {
            var missing = new List<string>();
            HarvestContent content = AssetDatabase.LoadAssetAtPath<HarvestContent>(Target);
            if (content == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Target));
                content = ScriptableObject.CreateInstance<HarvestContent>();
                AssetDatabase.CreateAsset(content, Target);
            }

            content.wheat = Bake(content, content.wheat, "Wheat_Clump", missing);
            content.corn = Bake(content, content.corn, "Corn_Clump", missing);
            content.sunflower = Bake(content, content.sunflower, "Sunflower_Clump", missing);
            content.stubble = Bake(content, content.stubble, "Stubble_Clump", missing);
            content.crop = Paint(content, content.crop, "HarvestCrop", missing);
            content.dust = Paint(content, content.dust, "HarvestDust", missing);
            content.combine = Model("Combine", missing);
            content.cropDuster = Model("CropDuster", missing);

            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            Debug.Log(missing.Count == 0 ? "Harvest content built." : "Harvest content built, still missing: " + string.Join(", ", missing));
        }

        static GameObject Model(string name, List<string> missing)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + name + ".fbx");
            if (model == null)
                missing.Add(name);
            return model;
        }

        static Material Paint(HarvestContent content, Material old, string name, List<string> missing)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Shaders + name + ".shader");
            if (shader == null)
            {
                missing.Add(name + ".shader");
                return old;
            }
            if (old == null)
            {
                old = new Material(shader) { name = name };
                AssetDatabase.AddObjectToAsset(old, content);
            }
            old.shader = shader;
            // keeps the instancing variant in the phone build
            old.enableInstancing = name == "HarvestCrop";
            EditorUtility.SetDirty(old);
            return old;
        }

        // All parts of a clump as one mesh in the space of the model, with the bend weight in the alpha of its colors.
        static Mesh Bake(HarvestContent content, Mesh old, string name, List<string> missing)
        {
            GameObject model = Model(name, missing);
            if (model == null)
                return old;
            var parts = new List<CombineInstance>();
            // the root of an import carries the turn from Blender's axes, it has to stay in
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null && !filter.name.StartsWith("COL_"))
                    for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                        parts.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = filter.transform.localToWorldMatrix });
            if (parts.Count == 0)
            {
                missing.Add(name + " (no mesh)");
                return old;
            }

            Mesh mesh = old;
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.AddObjectToAsset(mesh, content);
            }
            mesh.Clear();
            mesh.name = name;
            mesh.CombineMeshes(parts.ToArray(), true, true);
            Weigh(mesh, name);
            mesh.uv = null;
            mesh.uv2 = null;
            mesh.tangents = null;
            mesh.RecalculateBounds();
            mesh.Optimize();
            Vector3 size = mesh.bounds.size;
            Debug.Log($"{name}: {mesh.triangles.Length / 3} triangles, {mesh.vertexCount} vertices, {size.x:0.##} x {size.y:0.##} x {size.z:0.##} m");
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // An export without bend weights (all the same alpha) gets them from the height.
        static void Weigh(Mesh mesh, string name)
        {
            Color[] colors = mesh.colors;
            Vector3[] points = mesh.vertices;
            bool painted = colors.Length == points.Length;
            if (!painted)
            {
                Debug.LogWarning(name + " has no vertex colors, it gets one color.");
                colors = new Color[points.Length];
                for (int i = 0; i < colors.Length; i++)
                    colors[i] = name.StartsWith("Corn") ? new Color(0.45f, 0.5f, 0.2f) : new Color(0.85f, 0.66f, 0.23f);
            }
            float low = 1f, high = 0f;
            foreach (Color c in colors)
            {
                low = Mathf.Min(low, c.a);
                high = Mathf.Max(high, c.a);
            }
            if (!painted || high - low < 0.1f)
            {
                float top = Mathf.Max(0.01f, mesh.bounds.max.y);
                for (int i = 0; i < colors.Length; i++)
                    colors[i].a = Mathf.Clamp01(points[i].y / top);
            }
            mesh.colors = colors;
        }
    }
}
