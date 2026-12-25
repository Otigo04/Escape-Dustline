using System.Collections.Generic;
using System.IO;
using Dustline.Combat;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Dustline.EditorTools
{
    // The destructible pieces that take part in fights: explosive barrel, gas canister, crate, plank fence, sandbag wall.
    // Each is one renderer (the model's parts merged by material, so a piece costs one draw call per material), a collider
    // that stops bullets, a carving NavMeshObstacle (not the canister, too small to matter), a Destructible and for the
    // explosive ones an ExplosiveProp. Writes Prefabs/Destructibles, their meshes to Art/Destructibles and
    // Resources/Destructibles/DestructibleContent.asset with the numbers per map (DestructibleScatter). Uses the Deco
    // models and their materials, no new art. Safe to run again (keeps changed counts in the content asset).
    public static class DestructiblesBuilder
    {
        const string DecoFolder = "Assets/_Project/Art/Models/Deco";
        const string MeshFolder = "Assets/_Project/Art/Destructibles";
        const string PrefabFolder = "Assets/_Project/Prefabs/Destructibles";
        const string ContentPath = "Assets/_Project/Resources/Destructibles/DestructibleContent.asset";

        public const string Barrel = "Barrel_Explosive";
        public const string Canister = "GasCanister";
        public const string Crate = "Crate_Breakable";
        public const string Fence = "Fence_Planks";
        public const string Sandbags = "Sandbags_Wall";

        [MenuItem("Dustline/Build Destructibles")]
        public static void Build()
        {
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(PrefabFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(ContentPath));

            var prefabs = new Dictionary<string, GameObject>
            {
                [Barrel] = Make(Barrel, Merge("barrel", Barrel, 1), DestructibleKind.Explosive, 30f, new Color(0.55f, 0.12f, 0.08f), 0f,
                    explosive: (75f, 4.5f, 0.7f, true), capsule: true, obstacle: true),
                [Canister] = Make(Canister, CanisterMesh(), DestructibleKind.Explosive, 12f, new Color(0.75f, 0.15f, 0.1f), 0f,
                    explosive: (48f, 3.2f, 0.45f, false), capsule: true, obstacle: false),
                [Crate] = Make(Crate, Merge("crate", Crate, 1), DestructibleKind.Wood, 70f, new Color(0.52f, 0.36f, 0.2f), 0.22f, obstacle: true),
                [Fence] = Make(Fence, Merge("fence", Fence, 1), DestructibleKind.Wood, 45f, new Color(0.5f, 0.35f, 0.2f), 0.12f, obstacle: true),
                [Sandbags] = Make(Sandbags, Merge("sandbags", Sandbags, 2), DestructibleKind.Sandbag, 220f, new Color(0.72f, 0.64f, 0.46f), 0.35f, obstacle: true),
            };

            Content(prefabs);
            AssetDatabase.SaveAssets();
            Debug.Log("Destructibles built.");
        }

        // ----- meshes -----

        // The Deco model as one mesh with one submesh per material (layers > 1 stacks copies, for the sandbag wall).
        static (Mesh mesh, Material[] materials) Merge(string model, string meshName, int layers)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>($"{DecoFolder}/{model}.fbx");
            GameObject instance = Object.Instantiate(source);
            instance.transform.SetPositionAndRotation(Vector3.zero, source.transform.rotation);

            var byMaterial = new Dictionary<Material, List<CombineInstance>>();
            var order = new List<Material>();
            float height = 0f;
            foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || filter.sharedMesh == null)
                    continue;
                height = Mathf.Max(height, renderer.bounds.max.y);
            }

            foreach (MeshFilter filter in instance.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer == null || filter.sharedMesh == null)
                    continue;
                for (int sub = 0; sub < filter.sharedMesh.subMeshCount; sub++)
                {
                    Material material = renderer.sharedMaterials[Mathf.Min(sub, renderer.sharedMaterials.Length - 1)];
                    if (!byMaterial.TryGetValue(material, out List<CombineInstance> list))
                    {
                        list = new List<CombineInstance>();
                        byMaterial[material] = list;
                        order.Add(material);
                    }
                    for (int layer = 0; layer < layers; layer++)
                    {
                        // the second row of bags sits on the first, turned half a bag so the seams do not line up
                        Matrix4x4 lift = Matrix4x4.TRS(new Vector3(layer * 0.12f, layer * height * 0.92f, 0f), Quaternion.Euler(0f, layer * 180f, 0f), Vector3.one);
                        list.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = sub, transform = lift * filter.transform.localToWorldMatrix });
                    }
                }
            }
            Object.DestroyImmediate(instance);

            var parts = new List<CombineInstance>();
            foreach (Material material in order)
            {
                var part = new Mesh { indexFormat = IndexFormat.UInt32 };
                part.CombineMeshes(byMaterial[material].ToArray(), true, true);
                parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
            }

            var mesh = new Mesh { name = meshName, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), false, true);
            foreach (CombineInstance part in parts)
                Object.DestroyImmediate(part.mesh);
            mesh.RecalculateBounds();
            return (SaveMesh(mesh, meshName), order.ToArray());
        }

        // A red gas canister from simple shapes in the barrel's materials: body, shoulder, valve, handle.
        static (Mesh mesh, Material[] materials) CanisterMesh()
        {
            Material red = null, metal = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath($"{DecoFolder}/barrel.fbx"))
            {
                if (o is Material m && m.name.Contains("Red"))
                    red = m;
                else if (o is Material d && d.name.Contains("Metal"))
                    metal = d;
            }

            Mesh cylinder = Primitive(PrimitiveType.Cylinder);
            Mesh sphere = Primitive(PrimitiveType.Sphere);
            Mesh cube = Primitive(PrimitiveType.Cube);
            var body = new[]
            {
                new CombineInstance { mesh = cylinder, transform = Matrix4x4.TRS(new Vector3(0f, 0.3f, 0f), Quaternion.identity, new Vector3(0.36f, 0.3f, 0.36f)) },
                new CombineInstance { mesh = sphere, transform = Matrix4x4.TRS(new Vector3(0f, 0.6f, 0f), Quaternion.identity, new Vector3(0.36f, 0.16f, 0.36f)) }
            };
            var fittings = new[]
            {
                new CombineInstance { mesh = cylinder, transform = Matrix4x4.TRS(new Vector3(0f, 0.72f, 0f), Quaternion.identity, new Vector3(0.08f, 0.06f, 0.08f)) },
                new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(new Vector3(0f, 0.8f, 0f), Quaternion.identity, new Vector3(0.22f, 0.03f, 0.04f)) },
                new CombineInstance { mesh = cylinder, transform = Matrix4x4.TRS(new Vector3(0f, 0.02f, 0f), Quaternion.identity, new Vector3(0.38f, 0.02f, 0.38f)) }
            };

            var a = new Mesh();
            a.CombineMeshes(body, true, true);
            var b = new Mesh();
            b.CombineMeshes(fittings, true, true);
            var mesh = new Mesh { name = Canister };
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = a }, new CombineInstance { mesh = b } }, false, false);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
            mesh.RecalculateBounds();
            return (SaveMesh(mesh, Canister), new[] { red, metal });
        }

        static Mesh Primitive(PrimitiveType type)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static Mesh SaveMesh(Mesh mesh, string meshName)
        {
            string path = $"{MeshFolder}/{meshName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = meshName;
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ----- prefabs -----

        static GameObject Make(string prefabName, (Mesh mesh, Material[] materials) model, DestructibleKind kind, float health, Color debris, float rubble,
            (float damage, float radius, float fuse, bool big)? explosive = null, bool capsule = false, bool obstacle = true)
        {
            var root = new GameObject(prefabName);
            var visual = new GameObject("Model");
            visual.transform.SetParent(root.transform, false);
            visual.AddComponent<MeshFilter>().sharedMesh = model.mesh;
            var renderer = visual.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = model.materials;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            // small things cast no shadow (a canister's shadow is not worth a draw call)
            renderer.shadowCastingMode = kind == DestructibleKind.Explosive && explosive.HasValue && !explosive.Value.big ? ShadowCastingMode.Off : ShadowCastingMode.On;

            Bounds b = model.mesh.bounds;
            if (capsule)
            {
                var c = root.AddComponent<CapsuleCollider>();
                c.center = b.center;
                c.radius = Mathf.Max(b.extents.x, b.extents.z);
                c.height = b.size.y;
            }
            else
            {
                var c = root.AddComponent<BoxCollider>();
                c.center = b.center;
                c.size = b.size;
            }

            if (obstacle)
            {
                var o = root.AddComponent<NavMeshObstacle>();
                o.shape = NavMeshObstacleShape.Box;
                o.center = b.center;
                o.size = new Vector3(b.size.x + 0.1f, b.size.y, b.size.z + 0.1f);
                o.carving = true;
                o.carveOnlyStationary = true;
            }

            var destructible = root.AddComponent<Destructible>();
            destructible.Configure(kind, health, visual.transform, debris, rubble);
            if (explosive.HasValue)
                root.AddComponent<ExplosiveProp>().Configure(explosive.Value.damage, explosive.Value.radius, explosive.Value.fuse, explosive.Value.big);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{prefabName}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ----- content -----

        static void Content(Dictionary<string, GameObject> prefabs)
        {
            var content = AssetDatabase.LoadAssetAtPath<DestructibleContent>(ContentPath);
            bool fresh = content == null;
            if (fresh)
            {
                content = ScriptableObject.CreateInstance<DestructibleContent>();
                AssetDatabase.CreateAsset(content, ContentPath);
            }

            content.pieces = new[]
            {
                Piece(Barrel, prefabs, DestructibleKind.Explosive, ScatterSpot.Camp, 0.5f, true),
                Piece(Canister, prefabs, DestructibleKind.Explosive, ScatterSpot.Camp, 0.25f, true),
                Piece(Crate, prefabs, DestructibleKind.Wood, ScatterSpot.Cover, 0.55f, false),
                Piece(Fence, prefabs, DestructibleKind.Wood, ScatterSpot.Building, 1.05f, false),
                Piece(Sandbags, prefabs, DestructibleKind.Sandbag, ScatterSpot.Cover, 1f, false),
            };

            // first build only: the numbers per map (Valeria 112 m, Suburbs ~150 m); later builds keep edited numbers
            if (fresh || content.maps == null || content.maps.Length == 0)
            {
                content.maps = new[]
                {
                    Map("valeria", (Barrel, 10), (Canister, 6), (Crate, 12), (Fence, 6), (Sandbags, 6)),
                    Map("suburbs", (Barrel, 14), (Canister, 8), (Crate, 14), (Fence, 6), (Sandbags, 8)),
                };
            }

            // the Industrial Zone came later: added to an asset that exists already
            if (content.For("industrial") == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map("industrial", (Barrel, 22), (Canister, 12), (Crate, 16), (Fence, 0), (Sandbags, 10))
                };
                content.maps = maps.ToArray();
            }

            // so did Harvest Fields: fences and crates for the farms, few barrels (the wheat burns well enough)
            if (content.For("fields") == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map("fields", (Barrel, 12), (Canister, 8), (Crate, 16), (Fence, 8), (Sandbags, 8))
                };
                content.maps = maps.ToArray();
            }

            // and Tungelheim Depot: freight everywhere, barrels in the yards
            if (content.For("depot") == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map("depot", (Barrel, 18), (Canister, 10), (Crate, 20), (Fence, 4), (Sandbags, 8))
                };
                content.maps = maps.ToArray();
            }

            // and Blackpine Forest: only what hunters and lumberjacks carry in
            if (content.For("forest") == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map("forest", (Barrel, 9), (Canister, 8), (Crate, 16), (Fence, 5), (Sandbags, 4))
                };
                content.maps = maps.ToArray();
            }

            // and Kestrel Quarry: powder and fuel; all of it lands on the pit floor (DestructibleScatter)
            if (content.For("quarry") == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map("quarry", (Barrel, 14), (Canister, 6), (Crate, 10), (Fence, 0), (Sandbags, 6))
                };
                content.maps = maps.ToArray();
            }

            // and Old Tungelheim: crates of the market and the smugglers, few barrels, all on level 0 (streets, shops, tunnel)
            if (content.For(OldTownPlan.MapId) == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map(OldTownPlan.MapId, (Barrel, 9), (Canister, 6), (Crate, 14), (Fence, 0), (Sandbags, 5))
                };
                content.maps = maps.ToArray();
            }

            // and Checkpoint Zero: fuel in the queue, sandbags at the posts, crates of the customs, all of it on level 0
            if (content.For(CheckpointPlan.MapId) == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map(CheckpointPlan.MapId, (Barrel, 12), (Canister, 10), (Crate, 16), (Fence, 0), (Sandbags, 8))
                };
                content.maps = maps.ToArray();
            }

            // and Rust Harbor: fuel for the boats, crates of the market and the cannery, all of it on level 0
            if (content.For(HarborPlan.MapId) == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map(HarborPlan.MapId, (Barrel, 14), (Canister, 8), (Crate, 16), (Fence, 0), (Sandbags, 5))
                };
                content.maps = maps.ToArray();
            }

            // and Hollow Mine: powder, lamp oil and crates
            if (content.For(MinePlan.MapId) == null)
            {
                var maps = new List<DestructibleContent.MapScatter>(content.maps)
                {
                    Map(MinePlan.MapId, (Barrel, 10), (Canister, 6), (Crate, 12), (Fence, 0), (Sandbags, 3))
                };
                content.maps = maps.ToArray();
            }

            EditorUtility.SetDirty(content);
        }

        static DestructibleContent.Piece Piece(string id, Dictionary<string, GameObject> prefabs, DestructibleKind kind, ScatterSpot spot, float footprint, bool clusters) =>
            new DestructibleContent.Piece { id = id, prefab = prefabs[id], kind = kind, spot = spot, footprint = footprint, clusters = clusters };

        static DestructibleContent.MapScatter Map(string id, params (string piece, int count)[] counts)
        {
            var list = new DestructibleContent.Count[counts.Length];
            for (int i = 0; i < counts.Length; i++)
                list[i] = new DestructibleContent.Count { piece = counts[i].piece, count = counts[i].count };
            return new DestructibleContent.MapScatter { mapId = id, counts = list };
        }
    }
}
