using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // Collects everything that is only seen, bucket by bucket (parent and name), and folds each bucket into one mesh with
    // the palette material; glowing parts of it become a second one that is lit by itself. The dresser and the assembler
    // decide the buckets: 16 m chunks per floor for low clutter ("Chunk ..." and "Ground ..." are left alone by the
    // OcclusionFader), 8 m fields per floor and wall side for buildings, one per tall piece. The meshes go into binary
    // stores by map quarter and kind, so no file gets near GitHub's limit.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class IndustrialChunkMerger
    {
        public const string Folder = "Assets/_Project/Art/Models/Industrial/Generated";
        public const string PaletteTexture = Folder + "/IndustrialPalette.png";
        public const string PaletteMaterial = Folder + "/IndustrialPalette.mat";
        const string GlowMaterial = Folder + "/IndustrialGlow.mat";
        public const float ChunkSize = 16f, FieldSize = 8f, Tall = 2.3f, ShadowFrom = 1.4f;

        sealed class Bucket
        {
            public Transform Parent;
            public string Name, Store;
            public bool Shadows, Fades;
            public readonly Dictionary<Material, List<CombineInstance>> Solid = new Dictionary<Material, List<CombineInstance>>();
            public readonly Dictionary<Material, List<CombineInstance>> Glow = new Dictionary<Material, List<CombineInstance>>();
        }

        static readonly Dictionary<(Transform, string), Bucket> index = new Dictionary<(Transform, string), Bucket>();
        static readonly List<Bucket> buckets = new List<Bucket>();
        static readonly Dictionary<string, SuburbsMeshStore> stores = new Dictionary<string, SuburbsMeshStore>();
        static Material glow;

        public static int Renderers { get; private set; }
        public static long Triangles { get; private set; }

        public static void Begin()
        {
            index.Clear();
            buckets.Clear();
            stores.Clear();
            Renderers = 0;
            Triangles = 0;
            Directory.CreateDirectory(Folder);
            foreach (string old in Directory.GetFiles(Folder, "Ind_*.asset"))
                AssetDatabase.DeleteAsset(old.Replace('\\', '/'));
            SuburbsPalette.Begin(PaletteTexture, PaletteMaterial);

            glow = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterial);
            if (glow == null)
            {
                glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(glow, GlowMaterial);
            }
        }

        public static void End()
        {
            Flush();
            SuburbsPalette.End();
            glow.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PaletteTexture));
            glow.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(glow);
            AssetDatabase.SaveAssets();
            index.Clear();
            buckets.Clear();
            stores.Clear();
        }

        // Matrix: from the mesh to the world. The first call of a bucket decides its store, shadows and fading.
        public static void Add(Transform parent, string name, string store, bool shadows, bool fades, Mesh mesh, int sub, Material material, Matrix4x4 matrix, bool glows = false)
        {
            if (!index.TryGetValue((parent, name), out Bucket bucket))
            {
                bucket = new Bucket { Parent = parent, Name = name, Store = store, Shadows = shadows, Fades = fades };
                index[(parent, name)] = bucket;
                buckets.Add(bucket);
            }

            Dictionary<Material, List<CombineInstance>> target = glows ? bucket.Glow : bucket.Solid;
            if (material == null)
                material = IndustrialKit.Tint(Color.grey);
            if (!target.TryGetValue(material, out List<CombineInstance> list))
                target[material] = list = new List<CombineInstance>();
            list.Add(new CombineInstance { mesh = mesh, subMeshIndex = sub, transform = matrix });
        }

        // A whole model into a bucket. Its Anim_* parts become objects of their own under movers (null: they stand still
        // in the bucket like the rest).
        public static void AddModel(IndustrialKit.Model model, Matrix4x4 at, Transform parent, string name, string store, bool shadows, bool fades, Transform movers = null)
        {
            foreach (IndustrialKit.Part part in model.Parts)
                if (part.Moves == null || movers == null)
                    Add(parent, name, store, shadows, fades, part.Mesh, part.Sub, part.Material, at * part.Local, part.Glow);

            if (movers == null)
                return;
            foreach (var group in model.Parts.Where(p => p.Moves != null).GroupBy(p => p.Moves))
            {
                Matrix4x4 pivot = at * group.First().Pivot;
                var go = new GameObject(group.Key);
                go.transform.SetParent(movers, false);
                go.transform.SetPositionAndRotation(pivot.GetColumn(3), pivot.rotation);
                foreach (IndustrialKit.Part part in group)
                    Add(go.transform, model.Name + " moving", store, shadows, false, part.Mesh, part.Sub, part.Material, at * part.Local, part.Glow);
            }
        }

        public static void Store(Mesh mesh, string store)
        {
            if (!stores.TryGetValue(store, out SuburbsMeshStore asset))
                stores[store] = asset = SuburbsAssetStore.Create($"{Folder}/{store}.asset");
            SuburbsAssetStore.Add(asset, mesh);
        }

        // the store of a quarter of the map
        public static string Quarter(string kind, Vector3 at) => $"{kind}_{(at.z < 0f ? "S" : "N")}{(at.x < 0f ? "W" : "E")}";

        static void Flush()
        {
            foreach (Bucket bucket in buckets)
            {
                var go = new GameObject(bucket.Name);
                go.transform.SetParent(bucket.Parent, false);
                Matrix4x4 toLocal = go.transform.worldToLocalMatrix;
                if (bucket.Fades)
                    go.AddComponent<CameraRig.FadeGroup>();
                // pieces that are moved or live below a moved parent are not batched
                // and the light pools go dark in a blackout
                bool still = !Moves(bucket.Parent) && !bucket.Name.StartsWith("Light_");
                if (bucket.Solid.Count > 0)
                    Render(go, bucket, bucket.Solid, bucket.Name, toLocal, SuburbsPalette.Material, bucket.Shadows, still);
                if (bucket.Glow.Count > 0)
                {
                    GameObject lit = go;
                    if (bucket.Solid.Count > 0)
                    {
                        // keeps the start of the name, by which the OcclusionFader tells chunks from pieces
                        lit = new GameObject(bucket.Name + " Glow");
                        lit.transform.SetParent(go.transform, false);
                    }
                    Render(lit, bucket, bucket.Glow, bucket.Name + " Glow", toLocal, glow, false, still);
                }
            }
        }

        static bool Moves(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_") || t.name.StartsWith("Train") || t.name == "Vault_Door" || t.name == "Magnet_Hook" || t.name == "Press_Plate" || t.name == "Crossing_Barrier")
                    return true;
            return false;
        }

        static void Render(GameObject go, Bucket bucket, Dictionary<Material, List<CombineInstance>> parts, string name, Matrix4x4 toLocal, Material material, bool shadows, bool still)
        {
            if (toLocal != Matrix4x4.identity)
                foreach (List<CombineInstance> list in parts.Values)
                    for (int i = 0; i < list.Count; i++)
                    {
                        CombineInstance c = list[i];
                        c.transform = toLocal * c.transform;
                        list[i] = c;
                    }

            Mesh mesh = SuburbsPalette.Flatten(name, parts);
            Store(mesh, bucket.Store);
            Triangles += mesh.GetIndexCount(0) / 3;
            Renderers++;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (still)
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // Generated files over 50 MB, for the report of the builder.
        public static IEnumerable<string> TooBig()
        {
            foreach (string file in Directory.GetFiles(Folder, "*.asset"))
                if (new FileInfo(file).Length > 50L * 1024 * 1024)
                    yield return Path.GetFileName(file);
        }
    }
}
