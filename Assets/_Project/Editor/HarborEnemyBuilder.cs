using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dustline.Characters;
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
    // The Dschungelmungel of Rust Harbor: values, clothes, his parrot, his plants and everything he throws, what he carries,
    // his trophy, and his place in Resources/Enemies/EnemyContent.asset. Safe to run again: it writes only its own assets and
    // adds to the lists. Run it after Build Enemy Roster (that one writes the list anew).
    // Command line: -executeMethod Dustline.EditorTools.HarborEnemyBuilder.Build
    public static class HarborEnemyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Containers = Root + "/Containers";
        const string Models = "Assets/_Project/Art/Models/Harbor/Enemies";
        const string Icons = "Assets/_Project/UI/Icons";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";
        const string Trophy = "mungel_mask";
        // like the entry of the map in MapBosses
        const string Prefab = "Enemy_Dschungelmungel", Body = "CorpseDschungelmungel";
        const float Scale = 1.6f;
        const float Speed = 3.1f;

        static readonly string[] Parts =
        {
            "Mungel_Body", "Mungel_Head", "Mungel_Mask", "Mungel_MaskCracked", "Mungel_Buds", "Mungel_Vines", "Mungel_Bloom", "Captain_Peanut",
            "Acc_MungelCoconut", "Acc_MungelNutGold", "Acc_MungelMango", "Acc_MungelPeel", "Gertrude", "Liana_Post", "Mungel_Bush", "Mungel_Root",
            "Giant_Vine", "Vine_Bulb", "Grove_BlossomA", "Grove_BlossomB"
        };

        [MenuItem("Dustline/Build Harbor Enemies")]
        public static void Build()
        {
            CharacterClipBuilder.BuildBosses();
            foreach (string model in Parts)
                Readable($"{Models}/{model}.fbx");
            Icon($"{Icons}/{Trophy}.png");

            // before the trophy: EconomyContent hangs it into this body
            Corpse();
            EconomyContentBuilder.Build();
            var trophy = AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(i => i != null && i.Id == Trophy);
            if (trophy != null)
                Set(trophy, so => so.FindProperty("worldModel").objectReferenceValue = Model("Trophy_MungelMask"));
            else
                Debug.LogWarning($"Harbor enemies: item {Trophy} is missing in EconomyContent.");

            Dschungelmungel();
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log("Harbor enemies built: The Dschungelmungel.");
        }

        // CharacterBake reads the meshes in the game.
        static void Readable(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                throw new InvalidOperationException("Missing model: " + path);
            if (importer.isReadable && !importer.importAnimation)
                return;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        static void Icon(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureType == TextureImporterType.Sprite)
                return;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        // He has no gun: everything he does is in his scripts.
        static void Unarmed(string asset, EnemyRole role, float turn) => Set(Asset<EnemyDefinition>($"{Root}/Enemies/{asset}.asset"), so =>
        {
            so.FindProperty("weapon").objectReferenceValue = null;
            so.FindProperty("grenadeOnlyAtCover").boolValue = false;
            so.FindProperty("role").intValue = (int)role;
            so.FindProperty("aimLead").floatValue = 0f;
            so.FindProperty("aimNoise").floatValue = 0f;
            so.FindProperty("aimLockSeconds").floatValue = 0f;
            so.FindProperty("aimLine").boolValue = false;
            so.FindProperty("flankChance").floatValue = 0f;
            so.FindProperty("turnSpeed").floatValue = turn;
        });

        // Opens the prefab, changes it and saves it.
        static void Change(string asset, float speed, Action<GameObject> change)
        {
            string path = $"{EnemyRoster.PrefabFolder}/{asset}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = Model("Acc_MungelCoconut");
                avatar.FindProperty("runSpeed").floatValue = speed;
                avatar.ApplyModifiedPropertiesWithoutUndo();
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static Appearance Plain() => new Appearance { skinTone = 1, hairColor = 0, hair = "", hat = "", top = "top_black", pants = "pants_black", backpack = "" };

        static void Dschungelmungel()
        {
            // the name is also his id: the_dschungelmungel
            Call("Enemy", Prefab, "The Dschungelmungel", EnemyRank.Boss, 1550f, Speed, 20f, 4f, 7.5f, 0.6f, "Weapon_EnemyRanged", Body, null, 7f);
            Unarmed(Prefab, EnemyRole.Gunner, 320f);
            Call("EnemyPrefab", Prefab, "scrap_pistol", Scale, 1.6f * Scale, Plain(), new string[0]);
            Change(Prefab, Speed, root =>
            {
                var outfit = Ensure<MungelOutfit>(root);
                Field(outfit, "body", Model("Mungel_Body"));
                Field(outfit, "head", Model("Mungel_Head"));
                Field(outfit, "mask", Model("Mungel_Mask"));
                Field(outfit, "maskCracked", Model("Mungel_MaskCracked"));
                Field(outfit, "buds", Model("Mungel_Buds"));
                Field(outfit, "vines", Model("Mungel_Vines"));
                Field(outfit, "bloom", Model("Mungel_Bloom"));

                var boss = Ensure<DschungelmungelBoss>(root);
                Field(boss, "parrotModel", Model("Captain_Peanut"));
                Field(boss, "gertrudeModel", Model("Gertrude"));
                Field(boss, "nutModel", Model("Acc_MungelCoconut"));
                Field(boss, "goldModel", Model("Acc_MungelNutGold"));
                Field(boss, "mangoModel", Model("Acc_MungelMango"));
                Field(boss, "peelModel", Model("Acc_MungelPeel"));
                Field(boss, "rootModel", Model("Mungel_Root"));
                Field(boss, "bushModel", Model("Mungel_Bush"));
                Field(boss, "vineModel", Model("Giant_Vine"));
                Field(boss, "bulbModel", Model("Vine_Bulb"));
                Field(boss, "postModel", Model("Liana_Post"));
                Field(boss, "blossomModelA", Model("Grove_BlossomA"));
                Field(boss, "blossomModelB", Model("Grove_BlossomB"));
                Field(boss, "leash", HarborPlan.BossLeash);
                Ensure<BossAnimator>(root);
            });
        }

        // ----- what he leaves -----

        static void Corpse()
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }

            // without the item an entry stays empty and is left out
            LootEntry E(string id, float weight, int min = 1, int max = 1)
            {
                if (!items.TryGetValue(id, out ItemDefinition item))
                {
                    Debug.LogWarning($"Harbor enemies: item {id} is missing, The Dschungelmungel goes without it.");
                    return default;
                }
                return new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };
            }

            var table = LoadOrCreate<LootTable>($"{Containers}/Loot_CorpseDschungelmungel.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), E("metal", 20, 3, 5), E("cloth", 14, 2, 4), E("adrenaline", 15), E("gold_ring", 14));
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
            });

            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/Container_CorpseDschungelmungel.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = "corpsedschungelmungel";
                so.FindProperty("displayName").stringValue = "The Dschungelmungel";
                so.FindProperty("description").stringValue = "An apron with banana stains, a watering plan for eleven years, and a pay slip of the Queen of Bananas: M. Ungel, cook.";
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), E("ammo_rifle", 1f, 50, 70), E("medkit", 1f, 1, 2), E("adrenaline", 1f),
                    E("old_watch", 1f), E("pack_big", 0.15f));
                so.FindProperty("minItems").intValue = 2;
                so.FindProperty("maxItems").intValue = 3;
                so.FindProperty("searchSeconds").floatValue = 2.2f;
                so.FindProperty("revealSeconds").floatValue = 0.6f;
                so.FindProperty("bonusTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier3.asset");
                so.FindProperty("bonusMin").intValue = 1;
                so.FindProperty("bonusMax").intValue = 2;
            });
        }

        static void Entries(SerializedProperty list, params LootEntry[] entries)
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

        // ----- lists -----

        static void Content()
        {
            var content = AssetDatabase.LoadAssetAtPath<EnemyContent>(ContentPath);
            if (content == null)
                throw new InvalidOperationException("Missing " + ContentPath + ": run Dustline > Build Enemy Roster first.");
            var prefab = Asset<GameObject>($"{EnemyRoster.PrefabFolder}/{Prefab}.prefab");
            Append(content, "prefabs", prefab);
            // the cheat menu is a bonus
            var cheats = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CheatPath);
            if (cheats != null)
                Append(cheats, "enemies", prefab);
        }

        static void Append(Object asset, string property, GameObject prefab) => Set(asset, so =>
        {
            SerializedProperty list = so.FindProperty(property);
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == prefab)
                    return;
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = prefab;
        });

        // ----- helpers -----

        // The private ones of CombatContentBuilder, so all builders build alike.
        static void Call(string method, params object[] args)
        {
            MethodInfo m = typeof(CombatContentBuilder).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static);
            if (m == null)
                throw new MissingMethodException(nameof(CombatContentBuilder), method);
            m.Invoke(null, args);
        }

        // Sets a private serialized field, also one of a base class.
        static void Field(Component component, string name, object value)
        {
            for (Type t = component.GetType(); t != null && t != typeof(MonoBehaviour); t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field == null)
                    continue;
                field.SetValue(component, value);
                EditorUtility.SetDirty(component);
                return;
            }
            throw new MissingFieldException(component.GetType().Name, name);
        }

        static void Set(Object asset, Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static T Ensure<T>(GameObject root) where T : Component
        {
            T existing = root.GetComponent<T>();
            return existing != null ? existing : root.AddComponent<T>();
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

        static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException("Missing asset: " + path);
            return asset;
        }

        static GameObject Model(string model) => Asset<GameObject>($"{Models}/{model}.fbx");
    }
}
