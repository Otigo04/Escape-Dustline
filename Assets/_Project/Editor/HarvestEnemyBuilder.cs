using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Profile;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // The Reaper of Harvest Fields: his values, body, scythe and sickles, what he carries, his trophy, and his place in
    // Resources/Enemies/EnemyContent.asset. Safe to run again: it writes only its own assets and adds to the lists. Run
    // it after Build Enemy Roster (that one writes the list anew) and after Build Weapon Pack 2 (the Harvester LMG).
    // Command line: -executeMethod Dustline.EditorTools.HarvestEnemyBuilder.Build
    public static class HarvestEnemyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Containers = Root + "/Containers";
        const string Models = "Assets/_Project/Art/Models/Harvest/Enemies";
        const string ItemModels = "Assets/_Project/Art/Models/Items";
        const string Icons = "Assets/_Project/UI/Icons";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";
        const string Trophy = "reaper_sickle";
        const float Scale = 1.42f;
        const float Speed = 3.3f;

        static readonly Color Eyes = new Color(1f, 0.76f, 0.29f);

        [MenuItem("Dustline/Build Harvest Enemies")]
        public static void Build()
        {
            CharacterClipBuilder.BuildBosses();
            foreach (string model in new[] { "Reaper_Body", "Acc_ReaperHat", "Acc_ReaperScythe", "Acc_ReaperSickle" })
                Readable($"{Models}/{model}.fbx");
            Icon($"{Icons}/{Trophy}.png");

            Corpse();
            // the trophy, its icon and what the body holds (EconomyContent)
            EconomyContentBuilder.Build();
            var trophy = AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(i => i != null && i.Id == Trophy);
            if (trophy != null)
                Set(trophy, so => so.FindProperty("worldModel").objectReferenceValue = Asset<GameObject>($"{ItemModels}/{Trophy}.fbx"));

            Reaper();
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log("Harvest enemies built: The Reaper.");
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

        static void Reaper()
        {
            const string asset = EnemyRoster.Reaper;
            // walks up to the player: the scythe is his weapon, there is no gun
            Call("Enemy", asset, "The Reaper", EnemyRank.Boss, 1000f, Speed, 17f, 2.2f, 4f, 0.6f, "Weapon_EnemyRanged", "CorpseReaper", null, 7f);
            Set(Asset<EnemyDefinition>($"{Root}/Enemies/{asset}.asset"), so =>
            {
                so.FindProperty("weapon").objectReferenceValue = null;
                so.FindProperty("grenadeOnlyAtCover").boolValue = false;
                so.FindProperty("role").intValue = (int)EnemyRole.Stormer;
                so.FindProperty("aimLead").floatValue = 0f;
                so.FindProperty("aimNoise").floatValue = 0f;
                so.FindProperty("aimLockSeconds").floatValue = 0f;
                so.FindProperty("aimLine").boolValue = false;
                so.FindProperty("flankChance").floatValue = 0f;
                so.FindProperty("turnSpeed").floatValue = 300f;
            });

            var look = new Appearance { skinTone = 0, hairColor = 0, hair = "", hat = "", top = "top_black", pants = "pants_black", backpack = "" };
            Call("EnemyPrefab", asset, "scrap_pistol", Scale, 1.6f * Scale, look, new string[0]);

            string path = $"{EnemyRoster.PrefabFolder}/{asset}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = Model("Acc_ReaperScythe");
                avatar.FindProperty("runSpeed").floatValue = Speed;
                avatar.ApplyModifiedPropertiesWithoutUndo();

                Field(Ensure<IndustrialGear>(root), "parts", new[]
                {
                    new GearPart
                    {
                        name = "Hat", model = Model("Acc_ReaperHat"), bone = GearBone.Head,
                        blockOffset = new Vector3(0f, 0.3f, 0f), shape = PrimitiveType.Cylinder, size = new Vector3(0.75f, 0.06f, 0.75f), color = new Color(0.77f, 0.6f, 0.25f)
                    },
                    Eye("Glow L", -1f), Eye("Glow R", 1f)
                });

                var outfit = Ensure<ReaperOutfit>(root);
                Field(outfit, "body", Model("Reaper_Body"));
                Field(outfit, "sickle", Model("Acc_ReaperSickle"));

                var boss = Ensure<ReaperBoss>(root);
                Field(boss, "sickleModel", Model("Acc_ReaperSickle"));
                Field(boss, "handModels", new[] { "Scarecrow_A", "Scarecrow_B", "Scarecrow_C" }.Select(m => Asset<GameObject>($"Assets/_Project/Art/Models/Harvest/{m}.fbx")).ToArray());
                Field(boss, "leash", 30f);
                Ensure<BossAnimator>(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // In the dark of the hood: small, the only light on him.
        static GearPart Eye(string name, float side) => new GearPart
        {
            name = name, bone = GearBone.Head, shape = PrimitiveType.Sphere, glow = true, color = Eyes,
            blockOffset = new Vector3(0.056f * side, 0.105f, 0.148f) * CharacterVisual.ModelScale,
            size = new Vector3(0.046f, 0.03f, 0.03f) * CharacterVisual.ModelScale
        };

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
                    Debug.LogWarning($"Harvest enemies: item {id} is missing, the Reaper goes without it.");
                    return default;
                }
                return new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };
            }

            var table = LoadOrCreate<LootTable>($"{Containers}/Loot_CorpseReaper.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), E("cloth", 20, 3, 5), E("metal", 18, 2, 4), E("adrenaline", 15), E("old_watch", 15));
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
            });

            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/Container_CorpseReaper.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = "corpsereaper";
                so.FindProperty("displayName").stringValue = "The Reaper";
                so.FindProperty("description").stringValue = "Straw, sackcloth, and a name tag: Lindner.";
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), E("ammo_rifle", 1f, 40, 60), E("ammo_pistol", 1f, 30, 50), E("medkit", 1f), E("frag_grenade", 0.8f, 1, 2),
                    E("gold_ring", 0.8f), E("pack_big", 0.15f), E("harvester_lmg", 0.05f));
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
            var prefab = Asset<GameObject>($"{EnemyRoster.PrefabFolder}/{EnemyRoster.Reaper}.prefab");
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
