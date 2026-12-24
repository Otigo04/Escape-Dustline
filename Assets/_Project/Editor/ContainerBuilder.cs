using System.Collections.Generic;
using System.IO;
using Dustline.Loot;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // Builds the lootable containers: a loot table and a definition per container type (ScriptableObjects/Containers), a prefab
    // with model, collider and LootContainer (Prefabs/Containers), and puts them into the Raid scene.
    // Menus: Dustline > Build Containers, Dustline > Place Raid Containers.
    public static class ContainerBuilder
    {
        const string DataFolder = "Assets/_Project/ScriptableObjects/Containers";
        const string PrefabFolder = "Assets/_Project/Prefabs/Containers";
        const string ModelFolder = "Assets/_Project/Art/Models/Containers";
        const float ModelScale = 1.35f;

        struct Entry
        {
            public string item;
            public float weight;
            public int min, max;
            public Entry(string item, float weight, int min = 1, int max = 1) { this.item = item; this.weight = weight; this.min = min; this.max = max; }
        }

        struct Type
        {
            public string id, name, description, model;
            public int minItems, maxItems;
            public float searchSeconds;
            public Entry[] entries;
        }

        static readonly Type[] Types =
        {
            new Type
            {
                id = "supply_crate", name = "Supply Crate", model = "SupplyCrate", minItems = 2, maxItems = 5, searchSeconds = 2.0f,
                description = "A battered wooden crate. Scrap, cloth and the odd bandage.",
                entries = new[] { new Entry("scrap", 30, 1, 3), new Entry("cloth", 24, 1, 3), new Entry("metal", 30, 1, 3), new Entry("electronics", 8),
                    new Entry("bandage", 10, 1, 2), new Entry("energy_bar", 8), new Entry("painkillers", 4), new Entry("scrap_vest", 1.5f), new Entry("work_helmet", 1.5f),
                    new Entry("ammo_pistol", 14, 8, 20), new Entry("ammo_rifle", 5, 5, 12), new Entry("pack_small", 1.5f) }
            },
            new Type
            {
                id = "toolbox", name = "Toolbox", model = "Toolbox", minItems = 2, maxItems = 4, searchSeconds = 1.8f,
                description = "Rusty tools and spare parts. Good for crafting.",
                entries = new[] { new Entry("scrap", 28, 1, 3), new Entry("metal", 48, 2, 4), new Entry("electronics", 18, 1, 2), new Entry("old_watch", 2), new Entry("gold_ring", 1.5f),
                    new Entry("ammo_pistol", 8, 6, 14) }
            },
            new Type
            {
                id = "suitcase", name = "Suitcase", model = "Suitcase", minItems = 2, maxItems = 4, searchSeconds = 2.2f,
                description = "Somebody's luggage. Clothes, valuables and snacks.",
                entries = new[] { new Entry("cloth", 30, 2, 4), new Entry("old_watch", 8), new Entry("gold_ring", 5), new Entry("silver_locket", 6), new Entry("energy_bar", 10),
                    new Entry("bandage", 8), new Entry("painkillers", 5), new Entry("trail_boots", 3), new Entry("electronics", 5) }
            },
            new Type
            {
                id = "weapon_case", name = "Weapon Case", model = "WeaponCase", minItems = 2, maxItems = 3, searchSeconds = 3.0f,
                description = "A hard case with foam cut-outs. Guns and armor, if you are lucky.",
                entries = new[] { new Entry("scrap_pistol", 18), new Entry("dust_revolver", 16), new Entry("rattler_smg", 12), new Entry("hunting_rifle", 8), new Entry("dustline_ar", 4),
                    new Entry("scrap_vest", 14), new Entry("work_helmet", 10), new Entry("trail_boots", 8), new Entry("metal", 42, 2, 4), new Entry("electronics", 8), new Entry("adrenaline", 5),
                    new Entry("ammo_pistol", 16, 15, 30), new Entry("ammo_rifle", 14, 10, 25), new Entry("frag_grenade", 10), new Entry("pack_big", 3) }
            },
            new Type
            {
                id = "medical_box", name = "Medical Box", model = "MedicalBox", minItems = 2, maxItems = 4, searchSeconds = 2.0f,
                description = "A white first aid box with a red cross.",
                entries = new[] { new Entry("bandage", 34, 1, 3), new Entry("painkillers", 24, 1, 2), new Entry("medkit", 14), new Entry("adrenaline", 10), new Entry("energy_bar", 12) }
            },
            new Type
            {
                id = "duffel_bag", name = "Duffel Bag", model = "DuffelBag", minItems = 3, maxItems = 6, searchSeconds = 2.4f,
                description = "A stuffed military bag. A bit of everything.",
                entries = new[] { new Entry("scrap", 14, 1, 2), new Entry("cloth", 14, 1, 2), new Entry("metal", 20, 1, 3), new Entry("electronics", 8), new Entry("bandage", 8), new Entry("painkillers", 5),
                    new Entry("energy_bar", 7), new Entry("old_watch", 4), new Entry("gold_ring", 2), new Entry("silver_locket", 3), new Entry("scrap_vest", 3), new Entry("trail_boots", 3),
                    new Entry("medkit", 3), new Entry("rattler_smg", 2), new Entry("scrap_pistol", 3), new Entry("work_helmet", 2),
                    new Entry("ammo_pistol", 12, 10, 24), new Entry("ammo_rifle", 6, 6, 14), new Entry("frag_grenade", 5), new Entry("pack_small", 3), new Entry("pack_scout", 2.5f) }
            }
        };

        [MenuItem("Dustline/Build Containers")]
        public static void Build()
        {
            Directory.CreateDirectory(DataFolder);
            Directory.CreateDirectory(PrefabFolder);

            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items[item.Id] = item;
            }

            foreach (Type type in Types)
            {
                var entries = new List<LootEntry>();
                foreach (Entry e in type.entries)
                {
                    if (!items.TryGetValue(e.item, out ItemDefinition item))
                    {
                        Debug.LogWarning($"Container '{type.id}': item '{e.item}' not found, skipped.");
                        continue;
                    }

                    entries.Add(new LootEntry { item = item, weight = e.weight, minCount = e.min, maxCount = e.max });
                }

                LootTable table = LoadOrCreate<LootTable>($"{DataFolder}/Loot_{type.model}.asset");
                var tableObject = new SerializedObject(table);
                SerializedProperty list = tableObject.FindProperty("entries");
                list.arraySize = entries.Count;
                for (int i = 0; i < entries.Count; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = entries[i].item;
                    p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                    p.FindPropertyRelative("minCount").intValue = entries[i].minCount;
                    p.FindPropertyRelative("maxCount").intValue = entries[i].maxCount;
                }

                tableObject.FindProperty("minRolls").intValue = 1;
                tableObject.FindProperty("maxRolls").intValue = 2;
                tableObject.ApplyModifiedPropertiesWithoutUndo();

                ContainerDefinition def = LoadOrCreate<ContainerDefinition>($"{DataFolder}/Container_{type.model}.asset");
                var defObject = new SerializedObject(def);
                defObject.FindProperty("id").stringValue = type.id;
                defObject.FindProperty("displayName").stringValue = type.name;
                defObject.FindProperty("description").stringValue = type.description;
                defObject.FindProperty("table").objectReferenceValue = table;
                defObject.FindProperty("minItems").intValue = type.minItems;
                defObject.FindProperty("maxItems").intValue = type.maxItems;
                defObject.FindProperty("searchSeconds").floatValue = type.searchSeconds;
                defObject.FindProperty("revealSeconds").floatValue = 1f;
                defObject.ApplyModifiedPropertiesWithoutUndo();

                BuildPrefab(type, def);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Containers built: {Types.Length} types.");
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

        static void BuildPrefab(Type type, ContainerDefinition def)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{type.model}.fbx");
            if (model == null)
            {
                Debug.LogWarning($"Container model {type.model}.fbx is missing.");
                return;
            }

            var root = new GameObject("Container_" + type.model);
            root.transform.localScale = Vector3.one * ModelScale;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Model";

            // one box around the body (the lid is left out: it opens)
            Bounds bounds = default;
            bool first = true;
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
            {
                if (r.transform.IsChildOf(FindLid(visual.transform)))
                    continue;
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }

            var box = root.AddComponent<BoxCollider>();
            box.center = root.transform.InverseTransformPoint(bounds.center);
            box.size = new Vector3(bounds.size.x / ModelScale, bounds.size.y / ModelScale, bounds.size.z / ModelScale);

            var container = root.AddComponent<LootContainer>();
            var so = new SerializedObject(container);
            so.FindProperty("definition").objectReferenceValue = def;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Container_{type.model}.prefab");
            Object.DestroyImmediate(root);
        }

        static Transform FindLid(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Lid")
                    return t;
            return root;
        }

        // ----- Raid placement -----

        struct Spot
        {
            public string model;
            public float x, z, yaw;
            public Spot(string model, float x, float z, float yaw) { this.model = model; this.x = x; this.z = z; this.yaw = yaw; }
        }

        // Spread over the map, away from the start corner (-16, -16) and the extraction zone (16, 16). The weapon cases stand
        // close to enemies: more loot, more risk.
        static readonly Spot[] RaidSpots =
        {
            new Spot("SupplyCrate", -12f, -9f, 20f), new Spot("Toolbox", -6f, -14f, -30f), new Spot("DuffelBag", -14f, -2f, 80f),
            new Spot("Suitcase", -9f, 3f, 10f), new Spot("SupplyCrate", -4.5f, -2f, -15f), new Spot("MedicalBox", 0f, -9f, 35f),
            new Spot("WeaponCase", 8f, 4.5f, -20f), new Spot("Toolbox", 2f, 1.5f, 50f), new Spot("Suitcase", -9.5f, 10.5f, -40f),
            new Spot("SupplyCrate", -2f, 12.5f, 25f), new Spot("DuffelBag", 5f, 16f, -10f), new Spot("Toolbox", 12f, 9f, 60f),
            new Spot("MedicalBox", 14f, 3f, -25f), new Spot("SupplyCrate", 11f, -6f, 15f), new Spot("WeaponCase", -15f, 13f, 30f),
            new Spot("DuffelBag", 10.5f, 15f, -55f),
        };

        [MenuItem("Dustline/Place Raid Containers")]
        public static void PlaceInRaid()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Raid")
            {
                Debug.LogError("Open the Raid scene first.");
                return;
            }

            foreach (GameObject go in scene.GetRootGameObjects())
                if (go.name == "Containers")
                    Object.DestroyImmediate(go);

            var group = new GameObject("Containers");
            SceneManager.MoveGameObjectToScene(group, scene);
            foreach (Spot spot in RaidSpots)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/Container_{spot.model}.prefab");
                if (prefab == null)
                {
                    Debug.LogWarning($"Prefab for {spot.model} is missing. Run Dustline > Build Containers first.");
                    continue;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                instance.transform.SetParent(group.transform, false);
                instance.transform.position = new Vector3(spot.x, 0.02f, spot.z);
                instance.transform.rotation = Quaternion.Euler(0f, spot.yaw, 0f) * instance.transform.rotation;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Placed {RaidSpots.Length} containers in the Raid scene.");
        }
    }
}
