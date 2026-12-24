using System.Collections.Generic;
using System.Linq;
using Dustline.Loot;
using UnityEditor;
using UnityEngine;

namespace Dustline.EditorTools
{
    // The five crates of the Industrial Zone: tool cabinet, control cabinet, hazmat drum, payroll safe and armored crate. Loot
    // table, definition and prefab per type, models from tools/blender/make_industrial_crates.py. Only touches these five.
    // Menu: Dustline > Build Industrial Containers.
    public static class IndustrialContainerBuilder
    {
        const string DataFolder = "Assets/_Project/ScriptableObjects/Containers";
        const string PrefabFolder = "Assets/_Project/Prefabs/Containers";
        const string ModelFolder = "Assets/_Project/Art/Models/Containers";
        const float ModelScale = 1.25f;

        sealed class Kind
        {
            public string Id, Name, Description, Model;
            public int MinItems, MaxItems;
            public float SearchSeconds;
            // cabinet and safe have a door that swings, the others a lid that tilts
            public Vector3 Open = new Vector3(-105f, 0f, 0f);
            public (string item, float weight, int min, int max)[] Entries;
        }

        static readonly Vector3 Door = new Vector3(0f, 115f, 0f);

        static readonly Kind[] Kinds =
        {
            new Kind
            {
                Id = "tool_cabinet", Name = "Tool Cabinet", Model = "ToolCabinet", MinItems = 2, MaxItems = 5, SearchSeconds = 2f,
                Description = "A red workshop cart. Every drawer sticks, but the good tools are still inside.",
                Entries = new[] { ("metal", 34f, 2, 4), ("rusty_bolts", 16f, 1, 3), ("scrap", 12f, 1, 3), ("screwdriver_set", 12f, 1, 1), ("duct_tape", 10f, 1, 2), ("pipe_wrench", 9f, 1, 1),
                    ("oil_can", 8f, 1, 1), ("hand_drill", 5f, 1, 1), ("toolkit", 4f, 1, 1), ("spark_plug", 7f, 1, 2), ("nail_gun", 2.5f, 1, 1), ("thermite_powder", 1f, 1, 1) },
            },
            new Kind
            {
                Id = "control_cabinet", Name = "Control Cabinet", Model = "ControlCabinet", MinItems = 2, MaxItems = 4, SearchSeconds = 2.4f, Open = Door,
                Description = "The switchgear of a dead machine. Copper, fuses and boards, ready to be pulled out.",
                Entries = new[] { ("copper_wire", 24f, 1, 3), ("old_fuse", 18f, 1, 3), ("electronics", 18f, 1, 2), ("circuit_board", 9f, 1, 1), ("battery_pack", 9f, 1, 1), ("light_bulb", 7f, 1, 2),
                    ("energy_cell", 9f, 6, 16), ("pressure_gauge", 4f, 1, 1), ("transmitter", 1.5f, 1, 1), ("prototype_chip", 0.5f, 1, 1), ("fusion_cell", 0.4f, 1, 1) },
            },
            new Kind
            {
                Id = "hazmat_drum", Name = "Hazmat Drum", Model = "HazmatDrum", MinItems = 2, MaxItems = 4, SearchSeconds = 2f,
                Description = "A yellow drum with a warning label. Somebody hid chemicals in it, and fire bottles.",
                Entries = new[] { ("battery_acid", 18f, 1, 2), ("bleach", 14f, 1, 2), ("fertilizer", 12f, 1, 2), ("saltpeter", 10f, 1, 1), ("lighter_fluid", 9f, 1, 1), ("diesel_jug", 8f, 1, 1),
                    ("rubber_hose", 8f, 1, 1), ("fire_bottle", 7f, 1, 2), ("fuel_canister", 5f, 1, 1), ("propane_tank", 3.5f, 1, 1), ("thermite_powder", 2f, 1, 1), ("gas_analyzer", 1.2f, 1, 1) },
            },
            new Kind
            {
                Id = "payroll_safe", Name = "Payroll Safe", Model = "PayrollSafe", MinItems = 2, MaxItems = 3, SearchSeconds = 4f, Open = Door,
                Description = "The wages of the last shift were never paid out. The lock takes a while.",
                Entries = new[] { ("old_watch", 20f, 1, 1), ("silver_cutlery", 16f, 1, 1), ("silver_locket", 14f, 1, 1), ("gold_ring", 13f, 1, 1), ("pearl_necklace", 9f, 1, 1), ("brass_lighter", 8f, 1, 1),
                    ("whiskey", 7f, 1, 1), ("encrypted_phone", 5f, 1, 1), ("raider_ledger", 2f, 1, 1), ("gold_bar", 1.6f, 1, 1), ("cut_diamond", 0.8f, 1, 1) },
            },
            new Kind
            {
                Id = "armored_crate", Name = "Armored Crate", Model = "ArmoredCrate", MinItems = 2, MaxItems = 4, SearchSeconds = 3.2f,
                Description = "Steel, foam and a warning strip. The Foreman's crew ships its weapons in these.",
                Entries = new[] { ("energy_cell", 18f, 10, 24), ("ammo_rifle", 16f, 12, 28), ("ammo_pistol", 12f, 15, 30), ("frag_grenade", 10f, 1, 1), ("shock_grenade", 8f, 1, 1), ("nail_gun", 7f, 1, 1),
                    ("rattler_smg", 6f, 1, 1), ("arc_pistol", 5f, 1, 1), ("riot_helmet", 5f, 1, 1), ("plate_carrier", 4f, 1, 1), ("grinder_lmg", 1.6f, 1, 1), ("tesla_scatter", 1.2f, 1, 1),
                    ("plasma_rifle", 1f, 1, 1), ("dust_torch", 1f, 1, 1), ("rail_gun", 0.3f, 1, 1), ("metal", 20f, 2, 4) },
            },
        };

        [MenuItem("Dustline/Build Industrial Containers")]
        public static void Build()
        {
            var items = AssetDatabase.FindAssets("t:ItemDefinition").Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(i => i != null).GroupBy(i => i.Id).ToDictionary(g => g.Key, g => g.First());
            foreach (Kind kind in Kinds)
            {
                foreach (var e in kind.Entries.Where(e => !items.ContainsKey(e.item)))
                    Debug.LogWarning($"Container '{kind.Id}': item '{e.item}' not found, skipped.");
                var entries = kind.Entries.Where(e => items.ContainsKey(e.item)).ToArray();

                LootTable table = LoadOrCreate<LootTable>($"{DataFolder}/Loot_{kind.Model}.asset");
                var so = new SerializedObject(table);
                SerializedProperty list = so.FindProperty("entries");
                list.arraySize = entries.Length;
                for (int i = 0; i < entries.Length; i++)
                {
                    SerializedProperty p = list.GetArrayElementAtIndex(i);
                    p.FindPropertyRelative("item").objectReferenceValue = items[entries[i].item];
                    p.FindPropertyRelative("weight").floatValue = entries[i].weight;
                    p.FindPropertyRelative("minCount").intValue = entries[i].min;
                    p.FindPropertyRelative("maxCount").intValue = entries[i].max;
                }
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
                so.ApplyModifiedPropertiesWithoutUndo();

                ContainerDefinition def = LoadOrCreate<ContainerDefinition>($"{DataFolder}/Container_{kind.Model}.asset");
                so = new SerializedObject(def);
                so.FindProperty("id").stringValue = kind.Id;
                so.FindProperty("displayName").stringValue = kind.Name;
                so.FindProperty("description").stringValue = kind.Description;
                so.FindProperty("table").objectReferenceValue = table;
                so.FindProperty("minItems").intValue = kind.MinItems;
                so.FindProperty("maxItems").intValue = kind.MaxItems;
                so.FindProperty("searchSeconds").floatValue = kind.SearchSeconds;
                so.FindProperty("revealSeconds").floatValue = 1f;
                so.ApplyModifiedPropertiesWithoutUndo();
                BuildPrefab(kind, def);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Industrial containers built: {Kinds.Length} types.");
        }

        static void BuildPrefab(Kind kind, ContainerDefinition def)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{kind.Model}.fbx");
            if (model == null)
            {
                Debug.LogWarning($"Container model {kind.Model}.fbx is missing.");
                return;
            }

            var root = new GameObject("Container_" + kind.Model);
            root.transform.localScale = Vector3.one * ModelScale;
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
            visual.name = "Model";
            // the export looks to -Z, the front of a container is +Z
            visual.transform.rotation = Quaternion.Euler(0f, 180f, 0f) * visual.transform.rotation;
            Transform lid = visual.GetComponentsInChildren<Transform>(true).First(t => t.name == "Lid");

            Bounds? body = null;
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>().Where(r => !r.transform.IsChildOf(lid)))
            {
                Bounds b = body ?? r.bounds;
                b.Encapsulate(r.bounds);
                body = b;
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = body.Value.center / ModelScale;
            box.size = body.Value.size / ModelScale;

            var so = new SerializedObject(root.AddComponent<LootContainer>());
            so.FindProperty("definition").objectReferenceValue = def;
            so.FindProperty("openRotation").vector3Value = kind.Open;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/Container_{kind.Model}.prefab");
            Object.DestroyImmediate(root);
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
