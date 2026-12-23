using System.IO;
using System.Linq;
using System.Reflection;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Profile;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.EditorTools
{
    // The enemy roster on top of Build Combat Content / Build Suburbs Content: the four new types (tank, bomber, stormer,
    // marksman) with their guns, looks and parts, the aim and behaviour values of every type (lead, aim line, flanking,
    // grenades at cover campers), faster enemy bullets, the Rail Gun's pierce, and Resources/Enemies/EnemyContent.asset.
    // Touches only the values listed here, safe to run again. Run it again after Build Combat Content or Build Suburbs
    // Content (they set the raider's grenade back to none). Balance and numbers: docs/next-session.md.
    public static class EnemyRosterBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string WeaponFolder = Root + "/Weapons";
        const string EnemyFolder = Root + "/Enemies";
        const string CombatFolder = Root + "/Combat";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";

        [MenuItem("Dustline/Build Enemy Roster")]
        public static void Build()
        {
            NewTypes();
            Behaviour();
            Bullets();
            RailGun();
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log("Enemy roster built.");
        }

        // ----- the new types -----

        static void NewTypes()
        {
            // tank: long suppressive bursts with a wide spread, slow bullets, a long telegraph
            Gun("Weapon_TankLmg", "Tank LMG", damage: 3.5f, interval: 2.2f, range: 11f, spread: 14f, burst: 10, burstInterval: 0.1f, speed: 15f);
            // stormer: a short scattergun
            Gun("Weapon_StormerScatter", "Stormer Scattergun", damage: 4f, interval: 1.3f, range: 5.5f, spread: 26f, burst: 1, burstInterval: 0.1f, speed: 16f, pellets: 5);
            // marksman: one hard, fast shot after a long laser telegraph
            Gun("Weapon_MarksmanRifle", "Marksman Rifle", damage: 22f, interval: 3.2f, range: 20f, spread: 0.8f, burst: 1, burstInterval: 0.1f, speed: 32f);

            Enemy(EnemyRoster.Tank, "Tank", EnemyRank.Raider, health: 320f, speed: 2.0f, detection: 13f, min: 3f, max: 6.5f, windup: 0.8f,
                weapon: "Weapon_TankLmg", corpse: "CorpseRaider");
            Enemy(EnemyRoster.Bomber, "Bomber", EnemyRank.Scavenger, health: 45f, speed: 4.4f, detection: 14f, min: 0f, max: 0.5f, windup: 0.3f,
                weapon: "Weapon_EnemyRanged", corpse: "CorpseScavenger");
            Enemy(EnemyRoster.Stormer, "Stormer", EnemyRank.Raider, health: 90f, speed: 4.6f, detection: 14f, min: 1.5f, max: 3.5f, windup: 0.3f,
                weapon: "Weapon_StormerScatter", corpse: "CorpseRaider");
            Enemy(EnemyRoster.Marksman, "Marksman", EnemyRank.Raider, health: 60f, speed: 3.0f, detection: 20f, min: 12f, max: 17f, windup: 1.1f,
                weapon: "Weapon_MarksmanRifle", corpse: "CorpseRaider");
            // the bomber carries no gun, only the vest
            Set($"{EnemyFolder}/{EnemyRoster.Bomber}.asset", so => so.FindProperty("weapon").objectReferenceValue = null);

            // looks: own silhouettes and colors, not the raiders' random wardrobe
            Prefab(EnemyRoster.Tank, "grinder_lmg", 1.3f, 2.0f,
                new Appearance { skinTone = 1, hairColor = 0, hair = "", hat = "hat_helmet", top = "top_black", pants = "pants_black" },
                "Extra_Vest", "Extra_Tape", "Extra_Beard");
            Prefab(EnemyRoster.Bomber, "scrap_pistol", 0.98f, 1.6f,
                new Appearance { skinTone = 0, hairColor = 2, hair = "hair_mohawk", hat = "", top = "top_basic", pants = "pants_camo" },
                "Extra_Scarf", "Extra_Glasses");
            Prefab(EnemyRoster.Stormer, "sawed_off", 1.05f, 1.7f,
                new Appearance { skinTone = 2, hairColor = 1, hair = "hair_long", hat = "hat_goggles", top = "top_blue", pants = "pants_black" },
                "Extra_Scarf", "Extra_Tape");
            Prefab(EnemyRoster.Marksman, "ridge_dmr", 1.0f, 1.65f,
                new Appearance { skinTone = 1, hairColor = 0, hair = "", hat = "", top = "top_green", pants = "pants_camo" },
                "Extra_Hood", "Extra_Scarf", "Extra_Glasses");

            EditPrefab(EnemyRoster.Tank, root => Ensure<TankPlate>(root));
            EditPrefab(EnemyRoster.Bomber, root =>
            {
                Ensure<ExplosiveVest>(root);
                var avatar = new SerializedObject(root.GetComponent<Characters.EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = null;
                avatar.FindProperty("runSpeed").floatValue = 4.4f;
                avatar.ApplyModifiedPropertiesWithoutUndo();
            });
            EditPrefab(EnemyRoster.Stormer, root =>
            {
                var avatar = new SerializedObject(root.GetComponent<Characters.EnemyAvatar>());
                avatar.FindProperty("runSpeed").floatValue = 4.6f;
                avatar.ApplyModifiedPropertiesWithoutUndo();
            });
        }

        // ----- behaviour of every type -----

        static void Behaviour()
        {
            // role, lead, noise, lock, aim line, flank chance, tank turn speed
            Role("Enemy_Ranged", EnemyRole.Gunner, lead: 0f, noise: 0.3f, lockSeconds: 0f, line: false, flank: 0f);
            Role(EnemyRoster.Raider, EnemyRole.Gunner, lead: 0.6f, noise: 0.3f, lockSeconds: 0f, line: true, flank: 0.5f);
            Role(EnemyRoster.Rifleman, EnemyRole.Gunner, lead: 0.85f, noise: 0.2f, lockSeconds: 0f, line: true, flank: 0f);
            Role(EnemyRoster.Shotgunner, EnemyRole.Gunner, lead: 0.3f, noise: 0.3f, lockSeconds: 0f, line: false, flank: 0.5f);
            Role(EnemyRoster.Captain, EnemyRole.Gunner, lead: 0.75f, noise: 0.2f, lockSeconds: 0f, line: true, flank: 0f);
            Role(EnemyRoster.Warlord, EnemyRole.Gunner, lead: 0.5f, noise: 0.35f, lockSeconds: 0f, line: true, flank: 0f);
            Role(EnemyRoster.Tank, EnemyRole.Tank, lead: 0.4f, noise: 0.35f, lockSeconds: 0f, line: true, flank: 0f, turn: 70f);
            Role(EnemyRoster.Bomber, EnemyRole.Bomber, lead: 0f, noise: 0f, lockSeconds: 0f, line: false, flank: 0f);
            Role(EnemyRoster.Stormer, EnemyRole.Stormer, lead: 0.4f, noise: 0.3f, lockSeconds: 0f, line: false, flank: 0.6f);
            Role(EnemyRoster.Marksman, EnemyRole.Marksman, lead: 0.9f, noise: 0.15f, lockSeconds: 0.25f, line: true, flank: 0f);

            // raiders throw a grenade at a player who hides behind cover (not in the open)
            Set($"{EnemyFolder}/{EnemyRoster.Raider}.asset", so =>
            {
                so.FindProperty("grenade").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GrenadeDefinition>($"{CombatFolder}/Grenade_Enemy.asset");
                so.FindProperty("grenadeCooldown").floatValue = 12f;
                so.FindProperty("grenadeOnlyAtCover").boolValue = true;
            });
        }

        // Bullet speeds (all were 13 m/s): fast enough that leading works, slow enough that a side step after the
        // telegraph still beats it. Scavengers stay slow and dumb (learning curve).
        static void Bullets()
        {
            Speed("Weapon_EnemyRanged", 14f);
            Speed("Weapon_RaiderSmg", 18f);
            Speed("Weapon_RiflemanRifle", 24f);
            Speed("Weapon_RaiderShotgun", 16f);
            Speed("Weapon_CaptainRifle", 20f);
            Speed("Weapon_WarlordSmg", 15f);
        }

        // The Rail Gun stays the premium gun but no longer one-shots raiders: 52 per hit, every 0.6 s, six per charge,
        // goes through two bodies and the tank's plate. See WeaponPackBuilder (same values).
        static void RailGun()
        {
            Set($"{WeaponFolder}/Weapon_RailGun.asset", so =>
            {
                so.FindProperty("damage").floatValue = 52f;
                so.FindProperty("fireInterval").floatValue = 0.6f;
                so.FindProperty("magazineSize").intValue = 6;
                so.FindProperty("pierce").intValue = 2;
            });
            Set($"{Root}/Items/Item_RailGun.asset", so =>
                so.FindProperty("description").stringValue = "Through the plate, through him, through the one behind.");
        }

        static void Content()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ContentPath));
            var content = AssetDatabase.LoadAssetAtPath<EnemyContent>(ContentPath);
            if (content == null)
            {
                content = ScriptableObject.CreateInstance<EnemyContent>();
                AssetDatabase.CreateAsset(content, ContentPath);
            }

            GameObject[] prefabs = EnemyRoster.Regular.Concat(EnemyRoster.Bosses)
                .Select(n => AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{n}.prefab"))
                .Where(p => p != null).ToArray();
            var so = new SerializedObject(content);
            // the builders of the other maps add their own enemies to this list: they stay
            SerializedProperty listed = so.FindProperty("prefabs");
            GameObject[] others = Enumerable.Range(0, listed.arraySize).Select(i => listed.GetArrayElementAtIndex(i).objectReferenceValue as GameObject)
                .Where(p => p != null && !prefabs.Contains(p)).ToArray();
            SetArray(listed, prefabs.Concat(others).ToArray());
            so.FindProperty("veteranLoot").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier2.asset");
            so.FindProperty("championLoot").objectReferenceValue = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/LootTables/Loot_Tier3.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            // the cheat menu and the combat arena get the new types too
            var cheats = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Project/Resources/Cheats/CheatContent.asset");
            if (cheats != null)
            {
                var c = new SerializedObject(cheats);
                SerializedProperty list = c.FindProperty("enemies");
                var have = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToList();
                foreach (string n in new[] { EnemyRoster.Tank, EnemyRoster.Bomber, EnemyRoster.Stormer, EnemyRoster.Marksman })
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemyRoster.PrefabFolder}/{n}.prefab");
                    if (prefab != null && !have.Contains(prefab))
                    {
                        list.arraySize++;
                        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = prefab;
                    }
                }
                c.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ----- Suburbs: put the squads of SuburbsLayout into the scene again (only the enemies) -----

        [MenuItem("Dustline/Place Suburbs Enemies")]
        public static void PlaceSuburbsEnemies()
        {
            const string path = "Assets/_Project/Scenes/Raid_Suburbs.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            if (scene.IsValid() && scene.isDirty)
            {
                Debug.LogError("Raid_Suburbs has unsaved changes, not touching it.");
                return;
            }

            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                MethodInfo place = typeof(SuburbsBuilder).GetMethod("PlaceEnemies", BindingFlags.NonPublic | BindingFlags.Static);
                place.Invoke(null, new object[] { scene });
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log("Suburbs enemies placed.");
            }
            finally
            {
                if (!wasOpen)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        // ----- helpers (the private ones of CombatContentBuilder, through reflection, so both build alike) -----

        static object Call(string method, params object[] args) =>
            typeof(CombatContentBuilder).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);

        static void Gun(string asset, string name, float damage, float interval, float range, float spread, int burst, float burstInterval, float speed, int pellets = 1)
        {
            Call("EnemyGun", asset, name, damage, interval, range, spread, burst, burstInterval);
            Set($"{WeaponFolder}/{asset}.asset", so =>
            {
                so.FindProperty("projectileSpeed").floatValue = speed;
                so.FindProperty("pellets").intValue = pellets;
            });
        }

        static void Enemy(string asset, string name, EnemyRank rank, float health, float speed, float detection, float min, float max,
            float windup, string weapon, string corpse) =>
            Call("Enemy", asset, name, rank, health, speed, detection, min, max, windup, weapon, corpse, null, 7f);

        static void Prefab(string asset, string gun, float scale, float barHeight, Appearance look, params string[] extras) =>
            Call("EnemyPrefab", asset, gun, scale, barHeight, look, extras);

        static void Role(string asset, EnemyRole role, float lead, float noise, float lockSeconds, bool line, float flank, float turn = 0f)
        {
            Set($"{EnemyFolder}/{asset}.asset", so =>
            {
                so.FindProperty("role").intValue = (int)role;
                so.FindProperty("aimLead").floatValue = lead;
                so.FindProperty("aimNoise").floatValue = noise;
                so.FindProperty("aimLockSeconds").floatValue = lockSeconds;
                so.FindProperty("aimLine").boolValue = line;
                so.FindProperty("flankChance").floatValue = flank;
                if (turn > 0f)
                    so.FindProperty("turnSpeed").floatValue = turn;
            });
        }

        static void Speed(string asset, float speed) =>
            Set($"{WeaponFolder}/{asset}.asset", so => so.FindProperty("projectileSpeed").floatValue = speed);

        static void Set(string path, System.Action<SerializedObject> edit)
        {
            Object asset = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (asset == null)
            {
                Debug.LogWarning("Missing " + path);
                return;
            }
            var so = new SerializedObject(asset);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static void EditPrefab(string asset, System.Action<GameObject> edit)
        {
            string path = $"{EnemyRoster.PrefabFolder}/{asset}.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static T Ensure<T>(GameObject root) where T : Component
        {
            T existing = root.GetComponent<T>();
            return existing != null ? existing : root.AddComponent<T>();
        }

        static void SetArray(SerializedProperty list, GameObject[] values)
        {
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
