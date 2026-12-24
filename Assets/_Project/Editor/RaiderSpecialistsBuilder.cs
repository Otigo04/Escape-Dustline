using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dustline.Characters;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Profile;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dustline.EditorTools
{
    // The raiders' specialists and the camp chief: guns, values, looks, gear and abilities (Enemies/Raiders), and their place
    // in Resources/Enemies/EnemyContent.asset. Safe to run again: it writes only its own assets and adds to the lists. Models
    // come from tools/blender/make_raider_camps.py. Run it after Build Enemy Roster.
    // Command line: -executeMethod Dustline.EditorTools.RaiderSpecialistsBuilder.Build
    public static class RaiderSpecialistsBuilder
    {
        const string WeaponFolder = "Assets/_Project/ScriptableObjects/Weapons";
        const string EnemyFolder = "Assets/_Project/ScriptableObjects/Enemies";
        const string GunModels = "Assets/_Project/Art/Models/Items";
        const string WorkGear = "Assets/_Project/Art/Models/Industrial/Enemies";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";
        public const string CampModels = "Assets/_Project/Art/Models/Camps";

        [MenuItem("Dustline/Build Raider Specialists")]
        public static void Build()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { CampModels }))
                Readable(AssetDatabase.GUIDToAssetPath(guid));
            Guns();
            Enemies();
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log("Raider specialists built: " + string.Join(", ", EnemyRoster.Specialists.Append(EnemyRoster.CampChief)));
        }

        static void Guns()
        {
            Gun("Weapon_MedicPistol", "Medic Pistol", damage: 7f, interval: 1.4f, range: 11f, spread: 5f, burst: 2, burstInterval: 0.16f, speed: 18f);
            Gun("Weapon_GrenadierPistol", "Grenadier Sidearm", damage: 8f, interval: 1.3f, range: 8f, spread: 5f, burst: 1, burstInterval: 0.1f, speed: 17f);
            Gun("Weapon_HornblowerPistol", "Hornblower Machine Pistol", damage: 4f, interval: 1.5f, range: 12f, spread: 9f, burst: 4, burstInterval: 0.08f, speed: 18f);
            // every shot of the long burst (MachineGunAbility); fireInterval is the time from shot to shot
            Gun("Weapon_MachineGunner", "Raider Machine Gun", damage: 5f, interval: 0.11f, range: 14f, spread: 0f, burst: 1, burstInterval: 0.1f, speed: 19f);
            Gun("Weapon_TrapperRifle", "Trapper Rifle", damage: 14f, interval: 2.1f, range: 13f, spread: 2f, burst: 1, burstInterval: 0.1f, speed: 24f);
            Gun("Weapon_ChiefShotgun", "Chief Shotgun", damage: 5f, interval: 1.7f, range: 8.5f, spread: 22f, burst: 1, burstInterval: 0.1f, speed: 17f, pellets: 6);
        }

        static void Enemies()
        {
            Enemy(EnemyRoster.Medic, "Medic", health: 75f, speed: 3.5f, detection: 13f, min: 8f, max: 11f, windup: 0.45f, weapon: "Weapon_MedicPistol");
            Role(EnemyRoster.Medic, EnemyRole.Gunner, lead: 0.3f, noise: 0.4f, line: false, flank: 0f);
            Prefab(EnemyRoster.Medic, "service_pistol", 1f, Look(0, "top_basic", "pants_brown", "hair_short"), new[] { "Extra_Vest" }, 3.5f,
                Helmet("Acc_WhiteHelmet"), Pack("Medic Pack", "Acc_MedicPack"));
            Ability<MedicAbility>(EnemyRoster.Medic);

            Enemy(EnemyRoster.Grenadier, "Grenadier", health: 110f, speed: 2.8f, detection: 14f, min: 8f, max: 12.5f, windup: 0.5f, weapon: "Weapon_GrenadierPistol");
            Role(EnemyRoster.Grenadier, EnemyRole.Gunner, lead: 0.3f, noise: 0.4f, line: false, flank: 0f);
            Prefab(EnemyRoster.Grenadier, "scrap_launcher", 1.08f, Look(1, "top_green", "pants_camo", "hair_buzz"), new[] { "Extra_Beard", "Extra_Glasses" }, 2.8f,
                Pack("Shell Pack", "Acc_ShellPack"));
            Ability<GrenadierAbility>(EnemyRoster.Grenadier);

            Enemy(EnemyRoster.Hornblower, "Hornblower", health: 60f, speed: 4.6f, detection: 16f, min: 10f, max: 13f, windup: 0.4f, weapon: "Weapon_HornblowerPistol");
            Role(EnemyRoster.Hornblower, EnemyRole.Gunner, lead: 0.2f, noise: 0.5f, line: false, flank: 0f);
            Prefab(EnemyRoster.Hornblower, "machine_pistol", 0.94f, Look(2, "top_red", "pants_camo", "hair_mohawk"), new[] { "Extra_Scarf" }, 4.6f,
                Pack("Horn", "Acc_Horn"));
            Ability<HornAbility>(EnemyRoster.Hornblower);

            Enemy(EnemyRoster.MachineGunner, "Machine Gunner", health: 190f, speed: 2.4f, detection: 14f, min: 6f, max: 10.5f, windup: 0.6f, weapon: null);
            Role(EnemyRoster.MachineGunner, EnemyRole.Tank, lead: 0f, noise: 0f, line: false, flank: 0f, turn: 220f);
            Prefab(EnemyRoster.MachineGunner, "harvester_lmg", 1.18f, Look(1, "top_black", "pants_black", "hair_buzz"), new[] { "Extra_Vest", "Extra_Beard" }, 2.4f,
                Pack("Ammo Pack", "Acc_AmmoPack"));
            Ability<MachineGunAbility>(EnemyRoster.MachineGunner, ("gun", Asset<WeaponDefinition>($"{WeaponFolder}/Weapon_MachineGunner.asset")));

            Enemy(EnemyRoster.Trapper, "Trapper", health: 85f, speed: 3.4f, detection: 14f, min: 7f, max: 11f, windup: 0.6f, weapon: "Weapon_TrapperRifle");
            Role(EnemyRoster.Trapper, EnemyRole.Gunner, lead: 0.6f, noise: 0.3f, line: true, flank: 0f);
            Prefab(EnemyRoster.Trapper, "hunting_rifle", 1f, Look(0, "top_green", "pants_camo"), new[] { "Extra_Hood", "Extra_Tape" }, 3.4f,
                Pack("Trap Pack", "Acc_TrapPack"));
            Ability<TrapperAbility>(EnemyRoster.Trapper, ("model", Camp("Jaw_Trap")));

            Enemy(EnemyRoster.CampChief, "Camp Chief", health: 260f, speed: 3.1f, detection: 14f, min: 3.5f, max: 7f, windup: 0.55f, weapon: "Weapon_ChiefShotgun");
            Role(EnemyRoster.CampChief, EnemyRole.Tank, lead: 0.4f, noise: 0.3f, line: false, flank: 0f, turn: 260f);
            Prefab(EnemyRoster.CampChief, "pump_shotgun", 1.2f, Look(1, "top_red", "pants_black", "hair_mohawk"), new[] { "Extra_Vest", "Extra_Beard", "Extra_Tape" }, 3.1f,
                Pack("Banner", "Acc_ChiefBanner"),
                new GearPart { name = "Shoulders", model = Asset<GameObject>($"{WorkGear}/Acc_TirePlates.fbx"), bone = GearBone.Chest, offset = new Vector3(0f, -0.048f, 0f) });
            Ability<ChiefAbility>(EnemyRoster.CampChief);
        }

        // ----- gear -----

        static Appearance Look(int skin, string top, string pants, string hair = "") =>
            new Appearance { skinTone = skin, hairColor = skin, hair = hair, hat = "", top = top, pants = pants, backpack = "" };

        static GearPart Helmet(string model) => new GearPart
        {
            name = "Helmet", model = Asset<GameObject>($"{WorkGear}/{model}.fbx"), bone = GearBone.Head, offset = new Vector3(0f, 0.18f, 0f)
        };

        static GearPart Pack(string name, string model) => new GearPart { name = name, model = Camp(model), bone = GearBone.Chest, offset = new Vector3(0f, -0.298f, -0.4f) };

        static GameObject Camp(string model) => Asset<GameObject>($"{CampModels}/{model}.fbx");

        // CharacterBake reads the meshes in the game.
        static void Readable(string path)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.isReadable && !importer.importAnimation)
                return;
            importer.isReadable = true;
            importer.importAnimation = false;
            importer.SaveAndReimport();
        }

        // ----- lists -----

        static void Content()
        {
            GameObject[] prefabs = EnemyRoster.Specialists.Append(EnemyRoster.CampChief).Select(n => Asset<GameObject>($"{EnemyRoster.PrefabFolder}/{n}.prefab")).ToArray();
            Append(Asset<EnemyContent>(ContentPath), "prefabs", prefabs);
            DressedScavenger();
            var cheats = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CheatPath);
            if (cheats != null)
                Append(cheats, "enemies", prefabs);
        }

        // The scavenger for those who come during a raid: Enemy_Ranged with the figure of the scavengers in the tutorial map.
        static void DressedScavenger()
        {
            EnemyAvatar look = IndustrialBuilder.ScavengerLook(out GameObject keep);
            if (look == null)
            {
                Debug.LogError("No scavenger with a figure in the tutorial map: scavengers who come during a raid stay plain");
                return;
            }
            var man = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>($"{EnemyRoster.PrefabFolder}/{EnemyRoster.Scavenger}.prefab"));
            EditorUtility.CopySerialized(look, man.AddComponent<EnemyAvatar>());
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(man, $"{EnemyRoster.PrefabFolder}/Enemy_Scavenger.prefab");
            Object.DestroyImmediate(man);
            Object.DestroyImmediate(keep);
            var content = new SerializedObject(Asset<EnemyContent>(ContentPath));
            content.FindProperty("scavenger").objectReferenceValue = saved;
            content.ApplyModifiedPropertiesWithoutUndo();
        }

        // Adds what is not in the list yet, the rest stays as it is.
        static void Append(Object asset, string property, GameObject[] prefabs)
        {
            var so = new SerializedObject(asset);
            SerializedProperty list = so.FindProperty(property);
            var have = new HashSet<Object>(Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue));
            foreach (GameObject prefab in prefabs.Where(p => !have.Contains(p)))
            {
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = prefab;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        // ----- helpers (the private ones of CombatContentBuilder, through reflection, so all builders build alike) -----

        static void Call(string method, params object[] args)
        {
            MethodInfo m = typeof(CombatContentBuilder).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static);
            if (m == null)
                throw new MissingMethodException(nameof(CombatContentBuilder), method);
            m.Invoke(null, args);
        }

        static void Gun(string asset, string name, float damage, float interval, float range, float spread, int burst, float burstInterval, float speed, int pellets = 1)
        {
            Call("EnemyGun", asset, name, damage, interval, range, spread, burst, burstInterval);
            Set($"{WeaponFolder}/{asset}.asset", so =>
            {
                so.FindProperty("projectileSpeed").floatValue = speed;
                so.FindProperty("pellets").intValue = pellets;
            });
        }

        static void Enemy(string asset, string name, float health, float speed, float detection, float min, float max, float windup, string weapon)
        {
            Call("Enemy", asset, name, EnemyRank.Raider, health, speed, detection, min, max, windup, weapon ?? "Weapon_EnemyRanged", "CorpseRaider", null, 7f);
            Set($"{EnemyFolder}/{asset}.asset", so =>
            {
                // the ability is the weapon
                if (weapon == null)
                    so.FindProperty("weapon").objectReferenceValue = null;
                so.FindProperty("grenadeOnlyAtCover").boolValue = false;
            });
        }

        static void Role(string asset, EnemyRole role, float lead, float noise, bool line, float flank, float turn = 360f) =>
            Set($"{EnemyFolder}/{asset}.asset", so =>
            {
                so.FindProperty("role").intValue = (int)role;
                so.FindProperty("aimLead").floatValue = lead;
                so.FindProperty("aimNoise").floatValue = noise;
                so.FindProperty("aimLockSeconds").floatValue = 0f;
                so.FindProperty("aimLine").boolValue = line;
                so.FindProperty("flankChance").floatValue = flank;
                so.FindProperty("turnSpeed").floatValue = turn;
            });

        static void Prefab(string asset, string gun, float scale, Appearance look, string[] extras, float runSpeed, params GearPart[] gear)
        {
            var model = Asset<GameObject>($"{GunModels}/{gun}.fbx");
            // the base prefab always starts from the scavenger, so a second run gives the same result
            Call("EnemyPrefab", asset, "scrap_pistol", scale, 1.55f * scale, look, extras);
            Edit(asset, root =>
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = model;
                avatar.FindProperty("runSpeed").floatValue = runSpeed;
                avatar.ApplyModifiedPropertiesWithoutUndo();
                Field(Ensure<IndustrialGear>(root), "parts", gear);
            });
        }

        static void Ability<T>(string asset, params (string field, object value)[] values) where T : Component =>
            Edit(asset, root =>
            {
                T ability = Ensure<T>(root);
                foreach ((string field, object value) in values)
                    Field(ability, field, value);
            });

        static void Field(Component component, string name, object value)
        {
            FieldInfo field = component.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException(component.GetType().Name, name);
            field.SetValue(component, value);
            EditorUtility.SetDirty(component);
        }

        static void Edit(string asset, Action<GameObject> edit)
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

        static void Set(string path, Action<SerializedObject> edit)
        {
            Object asset = Asset<Object>(path);
            var so = new SerializedObject(asset);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        static T Ensure<T>(GameObject root) where T : Component
        {
            T existing = root.GetComponent<T>();
            return existing != null ? existing : root.AddComponent<T>();
        }

        static T Asset<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
                throw new InvalidOperationException("Missing asset: " + path);
            return asset;
        }
    }
}
