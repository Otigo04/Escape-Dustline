using System;
using System.Collections.Generic;
using System.IO;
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
    // The three bosses of Signal Mountain: values, bodies, what they hold, what they carry, their trophies, and their place in
    // Resources/Enemies/EnemyContent.asset. Safe to run again: it writes only its own assets and adds to the lists. Run it
    // after Build Enemy Roster (that one writes the list anew).
    // Command line: -executeMethod Dustline.EditorTools.SignalEnemyBuilder.Build
    public static class SignalEnemyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string Containers = Root + "/Containers";
        const string Models = "Assets/_Project/Art/Models/Signal/Enemies";
        const string Icons = "Assets/_Project/UI/Icons";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";

        static readonly string[] Parts =
        {
            "Lineman_Body", "Acc_LinemanGun", "Weatherman_Body", "Acc_WeathermanHorn", "Acc_WeathermanUmbrella", "Acc_WeathermanRibs", "Acc_WeathermanBalloon", "Announcer_Body", "Acc_AnnouncerStand",
            "Acc_AnnouncerPapers"
        };

        sealed class Boss
        {
            public string Prefab, Name, Corpse, Trophy, Body, Held, Words;
            public float Health, Speed, Scale, Near, Far, Leash;
            public (string id, float weight, int min, int max)[] Carries;
            public Action<GameObject> Dress;
        }

        static Boss[] Bosses => new[]
        {
            new Boss
            {
                Prefab = EnemyRoster.Lineman, Name = "The Lineman", Corpse = "CorpseLineman", Trophy = "lineman_spurs", Body = "Lineman_Body", Held = "Acc_LinemanGun",
                Health = 1350f, Speed = 3.6f, Scale = 1.35f, Near = 6f, Far = 11f, Leash = LinemanArena.Leash,
                Words = "Copper under his nails and a list of names, every one crossed out except the last: his own.",
                Carries = new[] { ("ammo_rifle", 1f, 40, 60), ("medkit", 1f, 1, 1), ("copper_wire", 1f, 2, 4), ("electronics", 1f, 1, 2) },
                Dress = root =>
                {
                    Field(Ensure<LinemanOutfit>(root), "body", Model("Lineman_Body"));
                    Ensure<LinemanBoss>(root);
                }
            },
            new Boss
            {
                Prefab = EnemyRoster.Weatherman, Name = "The Weatherman", Corpse = "CorpseWeatherman", Trophy = "weatherman_barometer", Body = "Weatherman_Body", Held = "Acc_WeathermanHorn",
                Health = 1550f, Speed = 2.9f, Scale = 1.7f, Near = 4f, Far = 8f, Leash = WeathermanArena.Leash,
                Words = "A pipe, a dry pair of socks, and tomorrow's forecast, already signed.",
                Carries = new[] { ("ammo_shell", 1f, 16, 28), ("medkit", 1f, 1, 1), ("frag_grenade", 1f, 1, 2), ("old_watch", 1f, 1, 1) },
                Dress = root =>
                {
                    var outfit = Ensure<WeathermanOutfit>(root);
                    Field(outfit, "body", Model("Weatherman_Body"));
                    Field(outfit, "umbrella", Model("Acc_WeathermanUmbrella"));
                    Field(outfit, "ribs", Model("Acc_WeathermanRibs"));
                    Field(outfit, "balloon", Model("Acc_WeathermanBalloon"));
                    Ensure<WeathermanBoss>(root);
                }
            },
            new Boss
            {
                Prefab = EnemyRoster.Announcer, Name = "The Announcer", Corpse = "CorpseAnnouncer", Trophy = "announcer_microphone", Body = "Announcer_Body", Held = "Acc_AnnouncerStand",
                Health = 1800f, Speed = 3.1f, Scale = 1.45f, Near = 5f, Far = 9f, Leash = AnnouncerArena.Leash,
                Words = "The last page of the news. It is about you, and it is dated yesterday.",
                Carries = new[] { ("ammo_rifle", 1f, 40, 60), ("medkit", 1f, 1, 1), ("walkie_talkie", 1f, 1, 1), ("gold_ring", 1f, 1, 1), ("pack_big", 0.15f, 1, 1) },
                Dress = root =>
                {
                    var outfit = Ensure<AnnouncerOutfit>(root);
                    Field(outfit, "body", Model("Announcer_Body"));
                    Field(outfit, "papers", Model("Acc_AnnouncerPapers"));
                    Ensure<AnnouncerBoss>(root);
                }
            }
        };

        [MenuItem("Dustline/Build Signal Enemies")]
        public static void Build()
        {
            foreach (string model in Parts)
                Readable($"{Models}/{model}.fbx");
            Boss[] bosses = Bosses;
            foreach (Boss b in bosses)
            {
                Icon($"{Icons}/{b.Trophy}.png");
                Corpse(b);
            }
            // the trophies, their icons and what the bodies hold (EconomyContent). It gives every item the plain look; the
            // models other builders have put on their trophies stay.
            Dictionary<string, GameObject> models = Items().ToDictionary(i => i.Key, i => i.Value.WorldModel);
            EconomyContentBuilder.Build();
            Dictionary<string, ItemDefinition> items = Items();
            foreach (KeyValuePair<string, GameObject> old in models)
                if (old.Value != null && items.TryGetValue(old.Key, out ItemDefinition item) && item.WorldModel != old.Value)
                    Set(item, so => so.FindProperty("worldModel").objectReferenceValue = old.Value);
            foreach (Boss b in bosses)
            {
                if (items.TryGetValue(b.Trophy, out ItemDefinition trophy))
                    Set(trophy, so => so.FindProperty("worldModel").objectReferenceValue = Model(b.Trophy));
                else
                    Debug.LogWarning($"Signal enemies: item {b.Trophy} is missing in EconomyContent.");
                Prefab(b);
                Content(b.Prefab);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("Signal enemies built: " + string.Join(", ", bosses.Select(b => b.Name)) + ".");
        }

        static Dictionary<string, ItemDefinition> Items()
        {
            var items = new Dictionary<string, ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { $"{Root}/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item != null && !string.IsNullOrEmpty(item.Id))
                    items[item.Id] = item;
            }
            return items;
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

        static void Prefab(Boss b)
        {
            // no gun of their own: the boss scripts do the harm
            Call("Enemy", b.Prefab, b.Name, EnemyRank.Boss, b.Health, b.Speed, 22f, b.Near, b.Far, 0.6f, "Weapon_EnemyRanged", b.Corpse, null, 7f);
            Set(Asset<EnemyDefinition>($"{Root}/Enemies/{b.Prefab}.asset"), so =>
            {
                so.FindProperty("weapon").objectReferenceValue = null;
                so.FindProperty("grenadeOnlyAtCover").boolValue = false;
                so.FindProperty("role").intValue = (int)EnemyRole.Gunner;
                so.FindProperty("aimLead").floatValue = 0f;
                so.FindProperty("aimNoise").floatValue = 0f;
                so.FindProperty("aimLockSeconds").floatValue = 0f;
                so.FindProperty("aimLine").boolValue = false;
                so.FindProperty("flankChance").floatValue = 0f;
                so.FindProperty("turnSpeed").floatValue = 220f;
            });

            var look = new Appearance { skinTone = 0, hairColor = 0, hair = "", hat = "", top = "top_black", pants = "pants_black", backpack = "" };
            Call("EnemyPrefab", b.Prefab, "scrap_pistol", b.Scale, 1.6f * b.Scale, look, new string[0]);

            string path = $"{EnemyRoster.PrefabFolder}/{b.Prefab}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = Model(b.Held);
                avatar.FindProperty("runSpeed").floatValue = b.Speed;
                avatar.ApplyModifiedPropertiesWithoutUndo();
                b.Dress(root);
                Field(root.GetComponent<BossBase>(), "leash", b.Leash);
                Ensure<BossAnimator>(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ----- what they leave -----

        static void Corpse(Boss b)
        {
            Dictionary<string, ItemDefinition> items = Items();

            // without the item an entry stays empty and is left out
            LootEntry E(string id, float weight, int min = 1, int max = 1)
            {
                if (items.TryGetValue(id, out ItemDefinition item))
                    return new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };
                Debug.LogWarning($"Signal enemies: item {id} is missing, {b.Name} goes without it.");
                return default;
            }

            var table = LoadOrCreate<LootTable>($"{Containers}/Loot_{b.Corpse}.asset");
            Set(table, so =>
            {
                Entries(so.FindProperty("entries"), E("metal", 20, 3, 5), E("cloth", 14, 2, 4), E("adrenaline", 15), E("gold_ring", 10));
                so.FindProperty("minRolls").intValue = 1;
                so.FindProperty("maxRolls").intValue = 2;
            });

            var body = LoadOrCreate<ContainerDefinition>($"{Containers}/Container_{b.Corpse}.asset");
            Set(body, so =>
            {
                so.FindProperty("id").stringValue = b.Corpse.ToLowerInvariant();
                so.FindProperty("displayName").stringValue = b.Name;
                so.FindProperty("description").stringValue = b.Words;
                so.FindProperty("table").objectReferenceValue = table;
                Entries(so.FindProperty("guaranteed"), b.Carries.Select(c => E(c.id, c.weight, c.min, c.max)).ToArray());
                so.FindProperty("minItems").intValue = 2;
                so.FindProperty("maxItems").intValue = 3;
                so.FindProperty("searchSeconds").floatValue = 4f;
                so.FindProperty("revealSeconds").floatValue = 1f;
                so.FindProperty("bonusTable").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier3.asset");
                so.FindProperty("bonusMin").intValue = 1;
                so.FindProperty("bonusMax").intValue = 2;
            });
        }

        // ----- lists -----

        static void Content(string name)
        {
            var content = AssetDatabase.LoadAssetAtPath<EnemyContent>(ContentPath);
            if (content == null)
                throw new InvalidOperationException("Missing " + ContentPath + ": run Dustline > Build Enemy Roster first.");
            var prefab = Asset<GameObject>($"{EnemyRoster.PrefabFolder}/{name}.prefab");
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
