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
    // The Poacher of Blackpine Forest: his values, furs, rifle, lamp and trap, what he carries, his trophy, and his place in
    // Resources/Enemies/EnemyContent.asset. Safe to run again: it writes only its own assets and adds to the lists. Run
    // it after Build Enemy Roster (that one writes the list anew).
    // Command line: -executeMethod Dustline.EditorTools.ForestEnemyBuilder.Build
    public static class ForestEnemyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Containers = Root + "/Containers";
        const string Models = "Assets/_Project/Art/Models/Forest/Enemies";
        const string Icons = "Assets/_Project/UI/Icons";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";
        const string Trophy = "poacher_whistle";
        // like EnemyRoster.Poacher
        const string Prefab = "Enemy_Poacher";
        const float Scale = 1.5f;
        const float Speed = 3.1f;

        static readonly Color Eyes = new Color(1f, 0.85f, 0.63f);

        [MenuItem("Dustline/Build Forest Enemies")]
        public static void Build()
        {
            CharacterClipBuilder.BuildBosses();
            foreach (string model in new[] { "Poacher_Body", "Acc_PoacherHat", "Acc_PoacherRifle", "Acc_PoacherLamp", "Acc_PoacherTrap" })
                Readable($"{Models}/{model}.fbx");
            Icon($"{Icons}/{Trophy}.png");

            Corpse();
            // the trophy, its icon and what the body holds (EconomyContent)
            EconomyContentBuilder.Build();
            var trophy = AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g))).FirstOrDefault(i => i != null && i.Id == Trophy);
            if (trophy != null)
                Set(trophy, so => so.FindProperty("worldModel").objectReferenceValue = Model(Trophy));

            Poacher();
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log("Forest enemies built: The Poacher.");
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

        static void Poacher()
        {
            const string asset = Prefab;
            // PoacherBoss fires the rifle: the ordinary shots of an enemy would come without his line on the ground
            Call("Enemy", asset, "The Poacher", EnemyRank.Boss, 1080f, Speed, 20f, 7f, 13f, 0.6f, "Weapon_EnemyRanged", "CorpsePoacher", null, 7f);
            Set(Asset<EnemyDefinition>($"{Root}/Enemies/{asset}.asset"), so =>
            {
                so.FindProperty("weapon").objectReferenceValue = null;
                so.FindProperty("grenadeOnlyAtCover").boolValue = false;
                so.FindProperty("role").intValue = (int)EnemyRole.Gunner;
                so.FindProperty("aimLead").floatValue = 0f;
                so.FindProperty("aimNoise").floatValue = 0f;
                so.FindProperty("aimLockSeconds").floatValue = 0f;
                so.FindProperty("aimLine").boolValue = false;
                so.FindProperty("flankChance").floatValue = 0f;
                so.FindProperty("turnSpeed").floatValue = 280f;
            });

            var look = new Appearance { skinTone = 0, hairColor = 0, hair = "", hat = "", top = "top_black", pants = "pants_black", backpack = "" };
            Call("EnemyPrefab", asset, "scrap_pistol", Scale, 1.6f * Scale, look, new string[0]);

            string path = $"{EnemyRoster.PrefabFolder}/{asset}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = Model("Acc_PoacherRifle");
                avatar.FindProperty("runSpeed").floatValue = Speed;
                avatar.ApplyModifiedPropertiesWithoutUndo();

                Field(Ensure<IndustrialGear>(root), "parts", new[]
                {
                    new GearPart
                    {
                        name = PoacherOutfit.Hat, model = Model("Acc_PoacherHat"), bone = GearBone.Head,
                        blockOffset = new Vector3(0f, 0.3f, 0f), shape = PrimitiveType.Cylinder, size = new Vector3(0.44f, 0.2f, 0.44f), color = new Color(0.36f, 0.26f, 0.2f)
                    },
                    Eye(PoacherOutfit.EyeL, -1f), Eye(PoacherOutfit.EyeR, 1f)
                });

                var outfit = Ensure<PoacherOutfit>(root);
                Field(outfit, "body", Model("Poacher_Body"));
                Field(outfit, "lamp", Model("Acc_PoacherLamp"));
                Field(outfit, "trap", Model("Acc_PoacherTrap"));

                var boss = Ensure<PoacherBoss>(root);
                Field(boss, "rifle", Asset<WeaponDefinition>($"{Root}/Weapons/Weapon_HuntingRifle.asset"));
                Field(boss, "leash", ForestPlan.BossLeash);
                Ensure<BossAnimator>(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Under the edge of the hat; the only thing of him to see while he aims in the dark.
        static GearPart Eye(string name, float side) => new GearPart
        {
            name = name, bone = GearBone.Head, shape = PrimitiveType.Sphere, glow = true, color = Eyes,
            blockOffset = new Vector3(0.053f * side, 0.111f, 0.146f) * CharacterVisual.ModelScale,
            size = new Vector3(0.036f, 0.024f, 0.022f) * CharacterVisual.ModelScale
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
                    Debug.LogWarning($"Forest enemies: item {id} is missing, the Poacher goes without it.");
                    return default;
                }
                return new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };
            }

            var table = LoadOrCreate<LootTable>($"{Containers}/Loot_CorpsePoacher.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), E("cloth", 20, 3, 5), E("metal", 18, 2, 4), E("adrenaline", 15), E("gold_ring", 10));
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
            });

            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/Container_CorpsePoacher.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = "corpsepoacher";
                so.FindProperty("displayName").stringValue = "The Poacher";
                so.FindProperty("description").stringValue = "Three name tags, a red mitten, and a list of the missing. The last name on it is his own: Kray.";
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), E("ammo_rifle", 1f, 60, 90), E("medkit", 1f), E("frag_grenade", 0.8f, 1, 2),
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
