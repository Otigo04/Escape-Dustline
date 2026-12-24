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
    // Paulingo of Checkpoint Zero and his crew: values, clothes, everything he throws, what he carries, his trophy, and his
    // place in Resources/Enemies/EnemyContent.asset. The Matchstick is in no list: only Paulingo brings him. Safe to run
    // again: it writes only its own assets and adds to the lists. Run it after Build Enemy Roster (that one writes the
    // list anew).
    // Command line: -executeMethod Dustline.EditorTools.CheckpointEnemyBuilder.Build
    public static class CheckpointEnemyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Containers = Root + "/Containers";
        const string Models = "Assets/_Project/Art/Models/Checkpoint/Enemies";
        const string Icons = "Assets/_Project/UI/Icons";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";
        const string Trophy = "paulingo_mask";
        // like the entry of the map in MapBosses
        const string Prefab = "Enemy_Paulingo", Crew = "Enemy_Matchstick", Body = "CorpsePaulingo";
        const float Scale = 1.35f, CrewScale = 0.72f;
        const float Speed = 3f, CrewSpeed = 3.6f;

        static readonly string[] Parts =
        {
            "Paulingo_Body", "Paulingo_Mask", "Paulingo_Face", "Paulingo_HoodUp", "Paulingo_HoodDown", "Paulingo_Burnt", "Matchstick_Body",
            "Acc_PaulingoBottle", "Acc_PaulingoSack", "Acc_PaulingoSackHeld", "Acc_PaulingoCanister", "Acc_PaulingoShotgun", "Acc_PaulingoCrate", "Acc_PaulingoSmoke",
            "Hydrant", "Hydrant_Cap", "GetawayCar"
        };

        [MenuItem("Dustline/Build Checkpoint Enemies")]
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
                Set(trophy, so => so.FindProperty("worldModel").objectReferenceValue = Model("Trophy_PaulingoMask"));
            else
                Debug.LogWarning($"Checkpoint enemies: item {Trophy} is missing in EconomyContent.");

            GameObject crew = Matchstick();
            Paulingo(crew);
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log("Checkpoint enemies built: Paulingo and his crew.");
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

        // Nobody here has a gun: everything they do is in their scripts.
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
        static GameObject Change(string asset, float speed, Action<GameObject> change)
        {
            string path = $"{EnemyRoster.PrefabFolder}/{asset}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = Model("Acc_PaulingoBottle");
                avatar.FindProperty("runSpeed").floatValue = speed;
                avatar.ApplyModifiedPropertiesWithoutUndo();
                change(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            return Asset<GameObject>(path);
        }

        static Appearance Black() => new Appearance { skinTone = 0, hairColor = 0, hair = "", hat = "", top = "top_black", pants = "pants_black", backpack = "" };

        static GameObject Matchstick()
        {
            // the name of a body is needed to make him, but he leaves none
            Call("Enemy", Crew, "Matchstick", EnemyRank.Scavenger, 26f, CrewSpeed, 60f, 6.5f, 9.5f, 0.6f, "Weapon_EnemyRanged", Body, null, 7f);
            Unarmed(Crew, EnemyRole.Gunner, 420f);
            Set(Asset<EnemyDefinition>($"{Root}/Enemies/{Crew}.asset"), so => so.FindProperty("corpse").objectReferenceValue = null);
            Call("EnemyPrefab", Crew, "scrap_pistol", CrewScale, 1.6f * CrewScale, Black(), new string[0]);
            return Change(Crew, CrewSpeed, root => Field(Ensure<Matchstick>(root), "body", Model("Matchstick_Body")));
        }

        static void Paulingo(GameObject crew)
        {
            Call("Enemy", Prefab, "Paulingo", EnemyRank.Boss, 1750f, Speed, 20f, 4.5f, 8.5f, 0.6f, "Weapon_EnemyRanged", Body, null, 7f);
            Unarmed(Prefab, EnemyRole.Gunner, 320f);
            Call("EnemyPrefab", Prefab, "scrap_pistol", Scale, 1.6f * Scale, Black(), new string[0]);
            Change(Prefab, Speed, root =>
            {
                var outfit = Ensure<PaulingoOutfit>(root);
                Field(outfit, "body", Model("Paulingo_Body"));
                Field(outfit, "mask", Model("Paulingo_Mask"));
                Field(outfit, "face", Model("Paulingo_Face"));
                Field(outfit, "hoodUp", Model("Paulingo_HoodUp"));
                Field(outfit, "hoodDown", Model("Paulingo_HoodDown"));
                Field(outfit, "burnt", Model("Paulingo_Burnt"));
                Field(outfit, "bottle", Model("Acc_PaulingoBottle"));
                Field(outfit, "sack", Model("Acc_PaulingoSack"));
                Field(outfit, "sackHeld", Model("Acc_PaulingoSackHeld"));
                Field(outfit, "canister", Model("Acc_PaulingoCanister"));
                Field(outfit, "shotgun", Model("Acc_PaulingoShotgun"));
                Field(outfit, "crate", Model("Acc_PaulingoCrate"));
                Field(outfit, "smoke", Model("Acc_PaulingoSmoke"));

                var boss = Ensure<PaulingoBoss>(root);
                Field(boss, "crewPrefab", crew);
                Field(boss, "bottleModel", Model("Acc_PaulingoBottle"));
                Field(boss, "hydrantModel", Model("Hydrant"));
                Field(boss, "capModel", Model("Hydrant_Cap"));
                Field(boss, "carModel", Model("GetawayCar"));
                Field(boss, "leash", CheckpointPlan.BossLeash);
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
                    Debug.LogWarning($"Checkpoint enemies: item {id} is missing, Paulingo goes without it.");
                    return default;
                }
                return new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };
            }

            var table = LoadOrCreate<LootTable>($"{Containers}/Loot_CorpsePaulingo.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), E("metal", 20, 3, 5), E("cloth", 14, 2, 4), E("adrenaline", 15), E("gold_ring", 14));
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
            });

            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/Container_CorpsePaulingo.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = "corpsepaulingo";
                so.FindProperty("displayName").stringValue = "Paulingo";
                so.FindProperty("description").stringValue = "Pockets full of matches, a stamp card from a bakery on the other side, and an application for a visa. Denied, eleven times.";
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), E("ammo_rifle", 1f, 50, 70), E("medkit", 1f, 1, 2), E("frag_grenade", 1f, 2, 3),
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
