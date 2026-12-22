using System;
using System.Collections.Generic;
using System.Linq;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Profile;
using Dustline.Raid;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // The wolves of Blackpine Forest: import of Forest_Wolf.fbx, three materials, three prefabs (wolf, alpha, hound), what
    // they leave, and Resources/Forest/WolfContent.asset, which the game reads. Safe to run again, writes only its own
    // assets. Run it after Build Economy Content (the loot needs the items); no other builder needs it.
    // Command line: -executeMethod Dustline.EditorTools.WolfBuilder.Build
    public static class WolfBuilder
    {
        const string Models = "Assets/_Project/Art/Models/Forest/Animals";
        const string ModelPath = Models + "/Forest_Wolf.fbx";
        const string Materials = "Assets/_Project/Art/Materials/Forest";
        const string Prefabs = "Assets/_Project/Prefabs/Forest";
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Containers = Root + "/Containers";
        const string ContentPath = "Assets/_Project/Resources/" + WolfContent.ResourcePath + ".asset";

        // The controller is as tall as a person: bullets fly level at the height of a gun.
        const float Height = 2f, Radius = 0.45f, Skin = 0.08f;

        [MenuItem("Dustline/Build Wolves")]
        public static void Build()
        {
            foreach (string folder in new[] { Materials, Prefabs, "Assets/_Project/Resources/Forest" })
                Folder(folder);
            AnimationClip[] clips = ImportModel();

            var content = LoadOrCreate<WolfContent>(ContentPath);
            content.wolf = Prefab("Wolf", WolfKind.Wolf, "Grey", 1f, clips);
            content.alpha = Prefab("Wolf_Alpha", WolfKind.Alpha, "Alpha", 1.22f, clips);
            content.hound = Prefab("Wolf_Hound", WolfKind.Hound, "Hound", 1.08f, clips);
            Bodies(content);
            EditorUtility.SetDirty(content);
            AssetDatabase.SaveAssets();
            Debug.Log("Wolves built: wolf, alpha and hound.");
        }

        // ----- model -----

        // The clips in the order of WolfVisual.ClipNames.
        static AnimationClip[] ImportModel()
        {
            if (!(AssetImporter.GetAtPath(ModelPath) is ModelImporter importer))
                throw new InvalidOperationException("Missing model: " + ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = importer.importLights = false;
            importer.importNormals = ModelImporterNormals.Import;
            // the paws are placed exactly
            importer.animationRotationError = importer.animationPositionError = 0.1f;
            importer.SaveAndReimport();

            var takes = new List<ModelImporterClipAnimation>();
            foreach (ModelImporterClipAnimation take in importer.defaultClipAnimations)
            {
                take.name = take.name.Substring(take.name.LastIndexOf('|') + 1);
                bool loop = Loops(take.name);
                take.loopTime = loop;
                take.loopPose = false;
                takes.Add(take);
            }
            importer.clipAnimations = takes.ToArray();
            importer.SaveAndReimport();

            AnimationClip[] found = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            return WolfVisual.ClipNames.Select(n => found.FirstOrDefault(c => c.name == n)
                ?? throw new InvalidOperationException($"{ModelPath} has no clip {n}.")).ToArray();
        }

        static bool Loops(string clip) => clip == "Idle" || clip == "Walk" || clip == "Trot" || clip == "Run" || clip == "Stalk";

        static Material Coat(string name)
        {
            string picture = $"{Models}/Wolf_{name}.png";
            if (!(AssetImporter.GetAtPath(picture) is TextureImporter importer))
                throw new InvalidOperationException("Missing texture: " + picture);
            // flat color cells: no filter, no compression, no smaller versions that would mix them
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            string path = $"{Materials}/Mat_Wolf_{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.08f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ----- prefab -----

        static Wolf Prefab(string name, WolfKind kind, string coat, float size, AnimationClip[] clips)
        {
            var root = new GameObject(name);
            try
            {
                var controller = root.AddComponent<CharacterController>();
                controller.height = Height;
                controller.radius = Radius;
                controller.skinWidth = Skin;
                controller.center = Vector3.zero;
                controller.minMoveDistance = 0.001f;
                Set(root.AddComponent<Health>(), so =>
                {
                    so.FindProperty("team").intValue = (int)Team.Enemy;
                    so.FindProperty("maxHealth").floatValue = WolfRules.Health(kind);
                });

                // the paws at the bottom of the controller, which floats by its skin over the ground
                var holder = new GameObject("Visual");
                holder.transform.SetParent(root.transform, false);
                holder.transform.localPosition = new Vector3(0f, -Height * 0.5f - Skin, 0f);
                holder.transform.localScale = Vector3.one * size;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), holder.transform);
                Transform body = Part(model.transform, "Body"), collar = Part(model.transform, "Collar");
                Material material = Coat(coat);
                foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = material;
                collar.gameObject.SetActive(kind == WolfKind.Hound);
                Animator animator = model.TryGetComponent(out Animator existing) ? existing : model.AddComponent<Animator>();
                animator.applyRootMotion = false;

                var visual = holder.AddComponent<WolfVisual>();
                Set(visual, so =>
                {
                    so.FindProperty("animator").objectReferenceValue = animator;
                    so.FindProperty("body").objectReferenceValue = body.GetComponent<Renderer>();
                    so.FindProperty("neck").objectReferenceValue = Part(model.transform, "Neck");
                    so.FindProperty("head").objectReferenceValue = Part(model.transform, "Head");
                    so.FindProperty("size").floatValue = size;
                    SerializedProperty list = so.FindProperty("clips");
                    list.arraySize = clips.Length;
                    for (int i = 0; i < clips.Length; i++)
                        list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
                });

                root.AddComponent<HitFlash>();
                Set(root.AddComponent<EnemyHealthBar>(), so =>
                {
                    so.FindProperty("height").floatValue = 0.55f * size;
                    so.FindProperty("width").floatValue = kind == WolfKind.Alpha ? 1.3f : 0.9f;
                });
                Set(root.AddComponent<Wolf>(), so =>
                {
                    so.FindProperty("kind").intValue = (int)kind;
                    so.FindProperty("visual").objectReferenceValue = visual;
                });
                return PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/{name}.prefab").GetComponent<Wolf>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static Transform Part(Transform model, string name) =>
            model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new InvalidOperationException($"{ModelPath} has no {name}.");

        // ----- what they leave -----

        static void Bodies(WolfContent content)
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }

            LootEntry E(string id, float weight, int min = 1, int max = 1)
            {
                if (!items.TryGetValue(id, out ItemDefinition item))
                {
                    Debug.LogWarning($"Wolves: item {id} is missing, they go without it.");
                    return default;
                }
                return new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };
            }

            // a coat, and what was left of the last one it met
            LootTable plain = Table("Loot_CorpseWolf", 1, 1, E("cloth", 30, 1, 2), E("jerky", 10), E("gold_tooth", 2), E("gold_ring", 1));
            LootTable good = Table("Loot_CorpseWolfAlpha", 1, 2, E("cloth", 20, 2, 4), E("jerky", 10, 1, 2), E("gold_tooth", 8), E("gold_ring", 6), E("silver_locket", 5));
            content.corpse = Body("Container_CorpseWolf", "corpsewolf", "Wolf", "A winter coat, and ribs under it.", plain, 1.2f, 1, 1, E("cloth", 0.6f, 1, 2));
            content.alphaCorpse = Body("Container_CorpseWolfAlpha", "corpsewolfalpha", "Pack Leader", "Old scars, and a collar worn through long ago.", good, 1.6f, 1, 2,
                E("cloth", 1f, 2, 3), E("jerky", 0.7f, 1, 2), E("gold_tooth", 0.5f));
            content.moonLoot = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier3.asset");
        }

        static LootTable Table(string name, int min, int max, params LootEntry[] entries)
        {
            var table = LoadOrCreate<LootTable>($"{Containers}/{name}.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), entries);
                so.FindProperty("minRolls").intValue = min;
                so.FindProperty("maxRolls").intValue = max;
            });
            return table;
        }

        static ContainerDefinition Body(string name, string id, string title, string text, LootTable table, float seconds, int min, int max, params LootEntry[] sure)
        {
            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/{name}.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("displayName").stringValue = title;
                so.FindProperty("description").stringValue = text;
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), sure);
                so.FindProperty("minItems").intValue = min;
                so.FindProperty("maxItems").intValue = max;
                so.FindProperty("searchSeconds").floatValue = seconds;
                so.FindProperty("revealSeconds").floatValue = 0.6f;
            });
            return body;
        }

        static void Entries(SerializedProperty list, LootEntry[] entries)
        {
            entries = entries.Where(e => e.item != null).ToArray();
            list.arraySize = entries.Length;
            for (int i = 0; i < entries.Length; i++)
            {
                SerializedProperty p = list.GetArrayElementAtIndex(i);
                p.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
                p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                p.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                p.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
            }
        }

        // ----- helpers -----

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = path.Substring(0, path.LastIndexOf('/'));
            Folder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(parent.Length + 1));
        }

        static void Set(Object asset, Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
