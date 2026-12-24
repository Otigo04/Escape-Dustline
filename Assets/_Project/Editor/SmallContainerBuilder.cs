using System.Collections.Generic;
using System.IO;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The small containers of the denser maps (Build 5): an ammo can, a footlocker and a scrap pile. Little inside, quick
    // to search, never a bonus roll from the zone's tier table (RaidVariety.SmallContainers). Models are built from
    // primitives here, no Blender step. Only touches these three types, so the economy goods mixed into the other
    // tables (EconomyLoot) stay. Menu: Dustline > Build Small Containers.
    public static class SmallContainerBuilder
    {
        const string DataFolder = "Assets/_Project/ScriptableObjects/Containers";
        const string PrefabFolder = "Assets/_Project/Prefabs/Containers";
        const string MaterialFolder = "Assets/_Project/Art/Materials/Containers";

        readonly struct Entry
        {
            public readonly string Item;
            public readonly float Weight;
            public readonly int Min, Max;

            public Entry(string item, float weight, int min = 1, int max = 1)
            {
                Item = item;
                Weight = weight;
                Min = min;
                Max = max;
            }
        }

        sealed class Kind
        {
            public string Id, Name, Description, Model;
            public int MinItems, MaxItems;
            public float SearchSeconds;
            public Entry[] Entries;
            public System.Action<Transform> Build;
        }

        static readonly Kind[] Kinds =
        {
            new Kind
            {
                Id = "ammo_can", Name = "Ammo Can", Model = "AmmoCan", MinItems = 1, MaxItems = 2, SearchSeconds = 1.2f,
                Description = "A rusty olive ammo can. A few rounds rattle inside.",
                Entries = new[] { new Entry("ammo_pistol", 30, 6, 14), new Entry("ammo_rifle", 16, 4, 10), new Entry("frag_grenade", 4), new Entry("scrap", 14), new Entry("metal", 10) },
                Build = AmmoCan,
            },
            new Kind
            {
                Id = "footlocker", Name = "Footlocker", Model = "Footlocker", MinItems = 1, MaxItems = 3, SearchSeconds = 1.6f,
                Description = "A soldier's chest at the foot of a bed. Clothes, snacks, the odd keepsake.",
                Entries = new[] { new Entry("cloth", 26, 1, 2), new Entry("energy_bar", 14), new Entry("bandage", 14), new Entry("painkillers", 6), new Entry("old_watch", 4),
                    new Entry("silver_locket", 3), new Entry("scrap", 14), new Entry("ammo_pistol", 8, 5, 10) },
                Build = Footlocker,
            },
            new Kind
            {
                Id = "scrap_pile", Name = "Scrap Pile", Model = "ScrapPile", MinItems = 1, MaxItems = 3, SearchSeconds = 1.5f,
                Description = "Sheet metal, pipes and an old tire. Something useful might be under it.",
                Entries = new[] { new Entry("scrap", 34, 1, 3), new Entry("metal", 26, 1, 3), new Entry("cloth", 16), new Entry("electronics", 8), new Entry("ammo_pistol", 4, 4, 8) },
                Build = ScrapPile,
            },
        };

        [MenuItem("Dustline/Build Small Containers")]
        public static void Build()
        {
            Directory.CreateDirectory(MaterialFolder);
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition"))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null)
                    items[item.Id] = item;
            }

            foreach (Kind kind in Kinds)
            {
                LootTable table = LoadOrCreate<LootTable>($"{DataFolder}/Loot_{kind.Model}.asset");
                var tableObject = new SerializedObject(table);
                SerializedProperty list = tableObject.FindProperty("entries");
                var found = new List<(ItemDefinition item, Entry entry)>();
                foreach (Entry e in kind.Entries)
                {
                    if (items.TryGetValue(e.Item, out ItemDefinition item))
                        found.Add((item, e));
                    else
                        Debug.LogWarning($"Container '{kind.Id}': item '{e.Item}' not found, skipped.");
                }

                list.arraySize = found.Count;
                for (int i = 0; i < found.Count; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = found[i].item;
                    p.FindPropertyRelative("weight").floatValue = found[i].entry.Weight;
                    p.FindPropertyRelative("minCount").intValue = found[i].entry.Min;
                    p.FindPropertyRelative("maxCount").intValue = found[i].entry.Max;
                }

                tableObject.FindProperty("minRolls").intValue = 1;
                tableObject.FindProperty("maxRolls").intValue = 2;
                tableObject.ApplyModifiedPropertiesWithoutUndo();

                ContainerDefinition def = LoadOrCreate<ContainerDefinition>($"{DataFolder}/Container_{kind.Model}.asset");
                var defObject = new SerializedObject(def);
                defObject.FindProperty("id").stringValue = kind.Id;
                defObject.FindProperty("displayName").stringValue = kind.Name;
                defObject.FindProperty("description").stringValue = kind.Description;
                defObject.FindProperty("table").objectReferenceValue = table;
                defObject.FindProperty("minItems").intValue = kind.MinItems;
                defObject.FindProperty("maxItems").intValue = kind.MaxItems;
                defObject.FindProperty("searchSeconds").floatValue = kind.SearchSeconds;
                defObject.FindProperty("revealSeconds").floatValue = 1f;
                defObject.ApplyModifiedPropertiesWithoutUndo();

                BuildPrefab(kind, def);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Small containers built: {Kinds.Length} types.");
        }

        static void BuildPrefab(Kind kind, ContainerDefinition def)
        {
            var root = new GameObject("Container_" + kind.Model);
            var model = new GameObject("Model").transform;
            model.SetParent(root.transform, false);
            kind.Build(model);

            var bounds = new Bounds();
            bool first = true;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }

            var box = root.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            var container = root.AddComponent<LootContainer>();
            var so = new SerializedObject(container);
            so.FindProperty("definition").objectReferenceValue = def;
            so.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Container_{kind.Model}.prefab");
            Object.DestroyImmediate(root);
        }

        // ----- models (meters, the origin on the ground in the middle) -----

        static void AmmoCan(Transform model)
        {
            Material olive = Mat("Small_Olive", new Color(0.31f, 0.35f, 0.2f));
            Material dark = Mat("Small_DarkMetal", new Color(0.18f, 0.18f, 0.17f));
            Material stencil = Mat("Small_Stencil", new Color(0.86f, 0.75f, 0.32f));
            Box(model, "Body", olive, new Vector3(0f, 0.17f, 0f), new Vector3(0.62f, 0.34f, 0.32f));
            Box(model, "Deco_Stripe", stencil, new Vector3(0f, 0.2f, 0.161f), new Vector3(0.36f, 0.05f, 0.01f));
            Transform lid = Hinge(model, new Vector3(0f, 0.34f, -0.17f));
            Box(lid, "LidTop", olive, new Vector3(0f, 0.03f, 0.17f), new Vector3(0.64f, 0.06f, 0.35f));
            Box(lid, "Deco_Handle", dark, new Vector3(0f, 0.08f, 0.17f), new Vector3(0.24f, 0.04f, 0.05f));
        }

        static void Footlocker(Transform model)
        {
            Material green = Mat("Small_LockerGreen", new Color(0.24f, 0.32f, 0.3f));
            Material brass = Mat("Small_Brass", new Color(0.72f, 0.58f, 0.3f));
            Material wood = Mat("Small_DarkWood", new Color(0.35f, 0.24f, 0.16f));
            Box(model, "Body", green, new Vector3(0f, 0.22f, 0f), new Vector3(0.95f, 0.44f, 0.55f));
            Box(model, "Deco_Skid", wood, new Vector3(0f, 0.02f, 0f), new Vector3(0.9f, 0.04f, 0.5f));
            foreach (float x in new[] { -0.45f, 0.45f })
                Box(model, "Deco_Corner", brass, new Vector3(x, 0.22f, 0.26f), new Vector3(0.07f, 0.44f, 0.05f));
            Transform lid = Hinge(model, new Vector3(0f, 0.44f, -0.28f));
            Box(lid, "LidTop", green, new Vector3(0f, 0.06f, 0.28f), new Vector3(0.97f, 0.12f, 0.57f));
            Box(lid, "Deco_Latch", brass, new Vector3(0f, 0.0f, 0.565f), new Vector3(0.12f, 0.12f, 0.03f));
        }

        static void ScrapPile(Transform model)
        {
            Material rust = Mat("Small_Rust", new Color(0.5f, 0.3f, 0.18f));
            Material steel = Mat("Small_Steel", new Color(0.48f, 0.5f, 0.52f));
            Material rubber = Mat("Small_Rubber", new Color(0.12f, 0.12f, 0.12f));
            Box(model, "Body", rust, new Vector3(0f, 0.12f, 0f), new Vector3(1.1f, 0.24f, 0.8f), new Vector3(0f, 8f, 0f));
            Box(model, "Deco_Sheet", steel, new Vector3(0.1f, 0.3f, -0.05f), new Vector3(0.9f, 0.04f, 0.6f), new Vector3(6f, -20f, 8f));
            Box(model, "Deco_Sheet", rust, new Vector3(-0.2f, 0.36f, 0.1f), new Vector3(0.6f, 0.04f, 0.5f), new Vector3(-10f, 35f, -5f));
            Cylinder(model, "Deco_Pipe", steel, new Vector3(0.15f, 0.42f, 0.15f), new Vector3(0.08f, 0.45f, 0.08f), new Vector3(0f, 60f, 88f));
            Cylinder(model, "Deco_Tire", rubber, new Vector3(-0.35f, 0.33f, -0.2f), new Vector3(0.5f, 0.06f, 0.5f), new Vector3(12f, 0f, 6f));
        }

        static Transform Hinge(Transform model, Vector3 at)
        {
            var lid = new GameObject("Lid").transform;
            lid.SetParent(model, false);
            lid.localPosition = at;
            return lid;
        }

        static void Box(Transform parent, string name, Material material, Vector3 at, Vector3 size, Vector3 euler = default) =>
            Part(PrimitiveType.Cube, parent, name, material, at, size, euler);

        static void Cylinder(Transform parent, string name, Material material, Vector3 at, Vector3 size, Vector3 euler) =>
            Part(PrimitiveType.Cylinder, parent, name, material, at, size, euler);

        static void Part(PrimitiveType type, Transform parent, string name, Material material, Vector3 at, Vector3 size, Vector3 euler)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Material Mat(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(material, path);
            return material;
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
