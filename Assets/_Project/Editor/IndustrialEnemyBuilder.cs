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
    // The ten enemies and three bosses of the Tungelheim Industrial Zone: their guns, values, looks, gear and abilities,
    // and their place in Resources/Enemies/EnemyContent.asset. Safe to run again: it writes only its own assets and adds
    // to the lists. Models that are not there yet are replaced by blocks with a warning and picked up on the next run.
    // Run it after Build Enemy Roster (that one writes the list anew) and after Build Industrial Weapons (boss bodies).
    // Command line: -executeMethod Dustline.EditorTools.IndustrialEnemyBuilder.Build
    public static class IndustrialEnemyBuilder
    {
        const string Root = "Assets/_Project/ScriptableObjects";
        const string WeaponFolder = Root + "/Weapons";
        const string EnemyFolder = Root + "/Enemies";
        const string GunModels = "Assets/_Project/Art/Models/Items";
        const string GearModels = "Assets/_Project/Art/Models/Industrial/Enemies";
        const string ContentPath = "Assets/_Project/Resources/Enemies/EnemyContent.asset";
        const string CheatPath = "Assets/_Project/Resources/Cheats/CheatContent.asset";

        static readonly Color Cyan = new Color(0.37f, 0.89f, 1f, 1f);
        static readonly Color Steel = new Color(0.42f, 0.45f, 0.47f);
        static readonly Color Rust = new Color(0.54f, 0.29f, 0.16f);
        static readonly Color Yellow = new Color(0.79f, 0.6f, 0.18f);
        static readonly Color White = new Color(0.79f, 0.77f, 0.72f);
        static readonly Color Dark = new Color(0.2f, 0.21f, 0.23f);

        static int missing;

        [MenuItem("Dustline/Build Industrial Enemies")]
        public static void Build()
        {
            missing = 0;
            CharacterClipBuilder.BuildBosses();
            Guns();
            Regulars();
            Bosses();
            Content();
            AssetDatabase.SaveAssets();
            Debug.Log($"Industrial enemies built, {missing} missing files (see warnings).");
        }

        // ----- guns -----

        static void Guns()
        {
            Gun("Weapon_Riveter", "Riveter Nail Gun", damage: 6f, interval: 1.1f, range: 13f, spread: 4f, burst: 3, burstInterval: 0.14f, speed: 18f);
            Gun("Weapon_LoaderScatter", "Loader Scattergun", damage: 4f, interval: 2f, range: 8f, spread: 24f, burst: 1, burstInterval: 0.1f, speed: 16f, pellets: 7);
            Gun("Weapon_ElectricianArc", "Electrician Arc Pistol", damage: 14f, interval: 1.4f, range: 11f, spread: 2f, burst: 1, burstInterval: 0.1f, speed: 18f, beam: Cyan);
            Gun("Weapon_WorkerPistol", "Worker Pistol", damage: 9f, interval: 1.2f, range: 10f, spread: 4f, burst: 1, burstInterval: 0.1f, speed: 16f);
            Gun("Weapon_OverseerCarbine", "Overseer Carbine", damage: 11f, interval: 1.1f, range: 14f, spread: 2f, burst: 1, burstInterval: 0.1f, speed: 22f);
            Gun("Weapon_DroneNeedle", "Drone Needler", damage: 4f, interval: 1.4f, range: 9f, spread: 6f, burst: 3, burstInterval: 0.09f, speed: 18f);
            Gun("Weapon_MiniTurret", "Mini Turret", damage: 5f, interval: 0.35f, range: 11f, spread: 2f, burst: 1, burstInterval: 0.1f, speed: 18f);
            Gun("Weapon_ForemanRivets", "Foreman Rivet Cannon", damage: 18f, interval: 2.2f, range: 16f, spread: 1f, burst: 3, burstInterval: 0.28f, speed: 24f);
            Gun("Weapon_DynamoArc", "Dynamo Arc", damage: 7f, interval: 1.8f, range: 12f, spread: 0f, burst: 1, burstInterval: 0.1f, speed: 15f, beam: Cyan);
            Gun("Weapon_CompactorScrap", "Compactor Scrap Cannon", damage: 5f, interval: 2.4f, range: 8f, spread: 32f, burst: 1, burstInterval: 0.1f, speed: 16f, pellets: 9);
        }

        // ----- the ten -----

        static void Regulars()
        {
            Enemy(EnemyRoster.Riveter, "Riveter", health: 80f, speed: 3.3f, detection: 14f, min: 6f, max: 10f, windup: 0.4f, weapon: "Weapon_Riveter");
            Role(EnemyRoster.Riveter, EnemyRole.Gunner, lead: 0.6f, noise: 0.3f, line: true, flank: 0.4f);
            Prefab(EnemyRoster.Riveter, "nail_gun", "rattler_smg", 1f, Look(1, "top_blue", "pants_brown"), new[] { "Extra_Vest" }, 3.3f,
                Helmet("Acc_YellowHelmet", Yellow));

            Enemy(EnemyRoster.Welder, "Welder", health: 130f, speed: 3f, detection: 13f, min: 1.8f, max: 3.4f, windup: 0.6f, weapon: null);
            Role(EnemyRoster.Welder, EnemyRole.Stormer, lead: 0f, noise: 0f, line: false, flank: 0.4f);
            Prefab(EnemyRoster.Welder, "dust_torch", "tesla_scatter", 1.08f, Look(0, "top_basic", "pants_black"), new[] { "Extra_Apron" }, 3f,
                Mask(), Pack("Gas Tank", "Acc_GasTank", new Color(0.66f, 0.21f, 0.17f)),
                Glow("Pilot Light", GearBone.Chest, new Vector3(0.3f, -0.05f, 0.42f), 0.09f, new Color(0.4f, 0.65f, 1f)));
            Ability<WelderAbility>(EnemyRoster.Welder);

            Enemy(EnemyRoster.Loader, "Loader", health: 240f, speed: 2.2f, detection: 12f, min: 3f, max: 5.5f, windup: 0.6f, weapon: "Weapon_LoaderScatter");
            Role(EnemyRoster.Loader, EnemyRole.Tank, lead: 0.3f, noise: 0.3f, line: false, flank: 0f, turn: 80f);
            Prefab(EnemyRoster.Loader, "sawed_off", "sawed_off", 1.22f, Look(2, "top_green", "pants_brown", "hair_buzz"), new[] { "Extra_Tape", "Extra_Beard" }, 2.2f,
                Door("Acc_SteelDoor", new Vector3(-0.24f, -0.83f, 0.5f), new Vector3(0.9f, 1.4f, 0.1f), Steel));
            Ability<ShieldPlate>(EnemyRoster.Loader);

            Enemy(EnemyRoster.Ripper, "Ripper", health: 70f, speed: 5f, detection: 14f, min: 0f, max: 1.4f, windup: 0.45f, weapon: null);
            Role(EnemyRoster.Ripper, EnemyRole.Stormer, lead: 0f, noise: 0f, line: false, flank: 0.6f);
            Prefab(EnemyRoster.Ripper, "Acc_SawBlade", "sawed_off", 1.02f, Look(1, "top_red", "pants_camo", "hair_mohawk"), new[] { "Extra_Scarf", "Extra_Tape" }, 5f);
            Ability<RipperAbility>(EnemyRoster.Ripper);

            Enemy(EnemyRoster.Electrician, "Electrician", health: 75f, speed: 3.2f, detection: 14f, min: 6f, max: 9f, windup: 0.45f, weapon: "Weapon_ElectricianArc");
            Role(EnemyRoster.Electrician, EnemyRole.Gunner, lead: 0.5f, noise: 0.3f, line: true, flank: 0f);
            Prefab(EnemyRoster.Electrician, "arc_pistol", "arc_pistol", 1f, Look(0, "top_blue", "pants_black"), new[] { "Extra_Glasses" }, 3.2f,
                Helmet("Acc_InsulatorHelm", new Color(0.24f, 0.37f, 0.47f)), Pack("Coil", "Acc_CoilPack", Rust));
            Ability<ElectricianAbility>(EnemyRoster.Electrician, ("every", 10f), ("minRange", 3f), ("maxRange", 11f), ("windup", 0.6f), ("flight", 0.6f), ("model", Gear("Tesla_Coil")));

            Enemy(EnemyRoster.Gasser, "Gasser", health: 85f, speed: 3f, detection: 13f, min: 5f, max: 8.5f, windup: 0.45f, weapon: "Weapon_WorkerPistol");
            Role(EnemyRoster.Gasser, EnemyRole.Gunner, lead: 0.4f, noise: 0.3f, line: false, flank: 0f);
            Prefab(EnemyRoster.Gasser, "scrap_pistol", "scrap_pistol", 1.02f, Look(1, "top_green", "pants_camo"), new[] { "Extra_Hood", "Extra_Glasses" }, 3f,
                Pack("Tanks", "Acc_GreenTanks", new Color(0.36f, 0.37f, 0.24f)));
            Ability<GasserAbility>(EnemyRoster.Gasser, ("every", 8f), ("minRange", 3f), ("maxRange", 11f), ("windup", 0.7f), ("flight", 0.8f));

            Enemy(EnemyRoster.Engineer, "Engineer", health: 70f, speed: 3.1f, detection: 14f, min: 6f, max: 9f, windup: 0.45f, weapon: "Weapon_WorkerPistol");
            Role(EnemyRoster.Engineer, EnemyRole.Gunner, lead: 0.4f, noise: 0.3f, line: false, flank: 0f);
            Prefab(EnemyRoster.Engineer, "scrap_pistol", "scrap_pistol", 1f, Look(2, "top_basic", "pants_brown", "hair_short", "hat_goggles"), new[] { "Extra_Vest" }, 3.1f,
                Pack("Tool Pack", "Acc_ToolPack", Yellow));
            Ability<EngineerAbility>(EnemyRoster.Engineer, ("turretWeapon", Asset<WeaponDefinition>($"{WeaponFolder}/Weapon_MiniTurret.asset")), ("turretModel", Gear("Turret_Small")));

            Enemy(EnemyRoster.Overseer, "Overseer", health: 120f, speed: 3f, detection: 16f, min: 8f, max: 12f, windup: 0.45f, weapon: "Weapon_OverseerCarbine");
            Role(EnemyRoster.Overseer, EnemyRole.Gunner, lead: 0.7f, noise: 0.2f, line: true, flank: 0f);
            Prefab(EnemyRoster.Overseer, "hunting_rifle", "hunting_rifle", 1.08f, Look(0, "top_black", "pants_basic"), new[] { "Extra_Vest", "Extra_Beard" }, 3f,
                Helmet("Acc_WhiteHelmet", White),
                new GearPart
                {
                    name = "Megaphone", model = Gear("Acc_Megaphone"), bone = GearBone.Chest, placed = true, offset = new Vector3(-0.34f, -0.18f, 0.12f),
                    blockOffset = new Vector3(-0.34f, -0.12f, 0.2f), size = new Vector3(0.16f, 0.16f, 0.32f), color = White
                });
            Ability<OverseerAura>(EnemyRoster.Overseer);

            Enemy(EnemyRoster.Slagger, "Slagger", health: 110f, speed: 2.6f, detection: 15f, min: 7f, max: 12f, windup: 0.8f, weapon: null);
            Role(EnemyRoster.Slagger, EnemyRole.Tank, lead: 0f, noise: 0f, line: false, flank: 0f, turn: 200f);
            Prefab(EnemyRoster.Slagger, null, null, 1.12f, Look(1, "top_black", "pants_black", "hair_buzz"), new[] { "Extra_Apron", "Extra_Glasses", "Extra_Beard" }, 2.6f,
                Pack("Slag Pot", "Acc_SlagPot", Dark), Glow("Slag", GearBone.Chest, new Vector3(0f, 0.06f, -0.42f), 0.26f, new Color(1f, 0.48f, 0.12f), onlyWithout: "Acc_SlagPot"));
            Ability<SlaggerAbility>(EnemyRoster.Slagger, ("every", 5f), ("minRange", 5f), ("maxRange", 14f), ("windup", 0.7f), ("flight", 0.9f));

            Enemy(EnemyRoster.Drone, "Spotter Drone", health: 35f, speed: 4.5f, detection: 15f, min: 4f, max: 7f, windup: 0.4f, weapon: "Weapon_DroneNeedle", corpse: null);
            Role(EnemyRoster.Drone, EnemyRole.Gunner, lead: 0.3f, noise: 0.4f, line: false, flank: 0f);
            Prefab(EnemyRoster.Drone, null, null, 1f, Look(0, "top_black", "pants_black"), new string[0], 4.5f);
            Edit(EnemyRoster.Drone, DroneFigure);
            Ability<DroneBody>(EnemyRoster.Drone, ("model", Gear("Drone_Spotter")));
        }

        // The drone keeps the capsule to be hit but has no figure, and the ramps are too steep for it.
        static void DroneFigure(GameObject root)
        {
            Object.DestroyImmediate(root.GetComponent<EnemyAvatar>());
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                MeshFilter filter = r.GetComponent<MeshFilter>();
                Object.DestroyImmediate(r);
                if (filter != null)
                    Object.DestroyImmediate(filter);
            }
            var body = root.GetComponent<CharacterController>();
            body.slopeLimit = 8f;
            body.stepOffset = 0.1f;
            var so = new SerializedObject(root.GetComponent<RangedEnemy>());
            so.FindProperty("muzzleHeight").floatValue = 0.45f;
            // long enough to see it drop
            so.FindProperty("deathDelay").floatValue = 0.45f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ----- bosses -----

        static void Bosses()
        {
            // the marksman's telegraph on purpose: a red line for the whole windup, fixed at the end, three rivets along it
            Enemy(EnemyRoster.Foreman, "The Foreman", health: 1000f, speed: 3f, detection: 18f, min: 4f, max: 9f, windup: 0.7f, weapon: "Weapon_ForemanRivets",
                corpse: "CorpseForeman", rank: EnemyRank.Boss);
            Role(EnemyRoster.Foreman, EnemyRole.Marksman, lead: 0.5f, noise: 0.25f, line: true, flank: 0f, turn: 220f, lockSeconds: 0.15f);
            Prefab(EnemyRoster.Foreman, "rivet_cannon", "grinder_lmg", 1.45f, Look(1, "top_black", "pants_brown"), new[] { "Extra_Apron", "Extra_Beard" }, 3f,
                Mask(), Shoulders("Rivet Shoulders", "Acc_RivetShoulders", Rust), Hammer());
            Ability<ForemanBoss>(EnemyRoster.Foreman, ("leash", 48f));
            Ability<BossAnimator>(EnemyRoster.Foreman);

            Enemy(EnemyRoster.Dynamo, "The Dynamo", health: 720f, speed: 3.3f, detection: 17f, min: 7f, max: 11f, windup: 0.6f, weapon: null,
                corpse: "CorpseDynamo", rank: EnemyRank.Boss);
            Role(EnemyRoster.Dynamo, EnemyRole.Gunner, lead: 0f, noise: 0f, line: false, flank: 0f);
            Prefab(EnemyRoster.Dynamo, "storm_coil", "tesla_scatter", 1.3f, Look(0, "top_blue", "pants_black", "hair_long"), new[] { "Extra_Vest", "Extra_Glasses" }, 3.3f,
                Helmet("Acc_InsulatorHelm", new Color(0.24f, 0.37f, 0.47f)), Pack("Coil", "Acc_CoilPack", Rust),
                Glow("Core", GearBone.Chest, new Vector3(0f, -0.08f, 0.32f), 0.17f, Cyan));
            Ability<DynamoBoss>(EnemyRoster.Dynamo, ("leash", 42f), ("arc", Asset<WeaponDefinition>($"{WeaponFolder}/Weapon_DynamoArc.asset")));
            Ability<BossAnimator>(EnemyRoster.Dynamo);

            Enemy(EnemyRoster.Compactor, "The Compactor", health: 900f, speed: 2.4f, detection: 16f, min: 2.5f, max: 6f, windup: 0.6f, weapon: "Weapon_CompactorScrap",
                corpse: "CorpseCompactor", rank: EnemyRank.Boss);
            Role(EnemyRoster.Compactor, EnemyRole.Tank, lead: 0.3f, noise: 0.3f, line: true, flank: 0f, turn: 105f);
            Prefab(EnemyRoster.Compactor, "scrap_launcher", "grinder_lmg", 1.5f, Look(2, "top_red", "pants_black", "hair_mohawk"), new[] { "Extra_Tape", "Extra_Beard" }, 2.4f,
                Door("Acc_CarDoor", new Vector3(-0.36f, -0.83f, 0.55f), new Vector3(1.3f, 1.5f, 0.12f), new Color(0.24f, 0.37f, 0.47f)),
                Shoulders("Tire Plates", "Acc_TirePlates", Dark));
            // half, not a quarter: he is a threat behind his door, not a wall that eats magazines
            Ability<ShieldPlate>(EnemyRoster.Compactor, ("frontFactor", 0.55f));
            Ability<CompactorBoss>(EnemyRoster.Compactor, ("leash", 42f));
            Ability<BossAnimator>(EnemyRoster.Compactor);
        }

        // ----- gear -----

        static Appearance Look(int skin, string top, string pants, string hair = "", string hat = "") =>
            new Appearance { skinTone = skin, hairColor = skin, hair = hair, hat = hat, top = top, pants = pants, backpack = "" };

        // The offsets are the ones of make_industrial_gear.py, for a model without its "Attach" point.
        static GearPart Helmet(string model, Color color) => new GearPart
        {
            name = "Helmet", model = Gear(model), bone = GearBone.Head, offset = new Vector3(0f, 0.18f, 0f),
            blockOffset = new Vector3(0f, 0.27f, 0f), shape = PrimitiveType.Sphere, size = new Vector3(0.56f, 0.36f, 0.6f), color = color
        };

        static GearPart Mask() => new GearPart
        {
            name = "Mask", model = Gear("Acc_WeldMask"), bone = GearBone.Head, offset = new Vector3(0f, -0.093f, 0f),
            blockOffset = new Vector3(0f, 0.1f, 0.2f), size = new Vector3(0.4f, 0.4f, 0.14f), color = Dark
        };

        static GearPart Pack(string name, string model, Color color) => new GearPart
        {
            name = name, model = Gear(model), bone = GearBone.Chest, offset = new Vector3(0f, -0.298f, -0.4f),
            blockOffset = new Vector3(0f, -0.02f, -0.36f), size = new Vector3(0.46f, 0.55f, 0.26f), color = color
        };

        static GearPart Shoulders(string name, string model, Color color) => new GearPart
        {
            name = name, model = Gear(model), bone = GearBone.Chest, offset = new Vector3(0f, model == "Acc_TirePlates" ? -0.048f : -0.028f, 0f),
            blockOffset = new Vector3(0f, 0.15f, 0f), size = new Vector3(0.95f, 0.16f, 0.4f), color = color
        };

        // In front of the body on the chest, not on the arm: the animated arm would swing it flat.
        static GearPart Door(string model, Vector3 origin, Vector3 size, Color color) => new GearPart
        {
            name = "Shield", model = Gear(model), bone = GearBone.Chest, placed = true, offset = origin,
            blockOffset = origin + Vector3.up * (size.y * 0.55f), size = size, color = color
        };

        // BossAnimator puts it into the left hand, its origin is the grip.
        static GearPart Hammer() => new GearPart
        {
            name = "Hammer", model = Gear("Acc_SledgeHammer"), bone = GearBone.Chest, placed = true,
            blockOffset = new Vector3(-0.4f, 0.1f, -0.1f), size = new Vector3(0.24f, 0.24f, 0.36f), color = Steel
        };

        static GearPart Glow(string name, GearBone bone, Vector3 at, float size, Color color, string onlyWithout = null) =>
            onlyWithout != null && File.Exists($"{GearModels}/{onlyWithout}.fbx")
                ? null
                : new GearPart { name = name, bone = bone, blockOffset = at, shape = PrimitiveType.Sphere, size = Vector3.one * size, color = color, glow = true };

        // ----- lists -----

        static void Content()
        {
            GameObject[] prefabs = EnemyRoster.Industrial.Concat(EnemyRoster.IndustrialBosses)
                .Select(n => Asset<GameObject>($"{EnemyRoster.PrefabFolder}/{n}.prefab")).ToArray();
            // the roster needs its asset, the cheat menu is a bonus
            var content = AssetDatabase.LoadAssetAtPath<EnemyContent>(ContentPath);
            if (content == null)
                throw new InvalidOperationException("Missing " + ContentPath + ": run Dustline > Build Enemy Roster first.");
            Append(content, "prefabs", prefabs);
            var cheats = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CheatPath);
            if (cheats != null)
                Append(cheats, "enemies", prefabs);
        }

        // Adds what is not in the list yet, the rest stays as it is.
        static void Append(Object asset, string property, GameObject[] prefabs)
        {
            var so = new SerializedObject(asset);
            SerializedProperty list = so.FindProperty(property);
            var have = new HashSet<Object>(Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue));
            foreach (GameObject prefab in prefabs.Where(p => p != null && !have.Contains(p)))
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

        static void Gun(string asset, string name, float damage, float interval, float range, float spread, int burst, float burstInterval, float speed,
            int pellets = 1, Color beam = default)
        {
            Call("EnemyGun", asset, name, damage, interval, range, spread, burst, burstInterval);
            Set($"{WeaponFolder}/{asset}.asset", so =>
            {
                so.FindProperty("projectileSpeed").floatValue = speed;
                so.FindProperty("pellets").intValue = pellets;
                so.FindProperty("beamColor").colorValue = beam;
            });
        }

        static void Enemy(string asset, string name, float health, float speed, float detection, float min, float max, float windup, string weapon,
            string corpse = "CorpseRaider", EnemyRank rank = EnemyRank.Raider)
        {
            string body = corpse ?? "CorpseRaider";
            if (AssetDatabase.LoadAssetAtPath<ContainerDefinition>($"{Root}/Containers/Container_{body}.asset") == null)
            {
                Missing($"Container_{body} (run Dustline > Build Industrial Weapons first), {name} carries the Warlord's body for now");
                body = "CorpseWarlord";
            }

            Call("Enemy", asset, name, rank, health, speed, detection, min, max, windup, weapon ?? "Weapon_EnemyRanged", body, null, 7f);
            Set($"{EnemyFolder}/{asset}.asset", so =>
            {
                // the ability is the weapon
                if (weapon == null)
                    so.FindProperty("weapon").objectReferenceValue = null;
                if (corpse == null)
                    so.FindProperty("corpse").objectReferenceValue = null;
                so.FindProperty("grenadeOnlyAtCover").boolValue = false;
            });
        }

        static void Role(string asset, EnemyRole role, float lead, float noise, bool line, float flank, float turn = 360f, float lockSeconds = 0f) =>
            Set($"{EnemyFolder}/{asset}.asset", so =>
            {
                so.FindProperty("role").intValue = (int)role;
                so.FindProperty("aimLead").floatValue = lead;
                so.FindProperty("aimNoise").floatValue = noise;
                so.FindProperty("aimLockSeconds").floatValue = lockSeconds;
                so.FindProperty("aimLine").boolValue = line;
                so.FindProperty("flankChance").floatValue = flank;
                so.FindProperty("turnSpeed").floatValue = turn;
            });

        // gun: an item model or a hand part (Acc_), null for empty hands. spare: an item model that surely exists.
        static void Prefab(string asset, string gun, string spare, float scale, Appearance look, string[] extras, float runSpeed, params GearPart[] gear)
        {
            GameObject model = gun == null ? null : gun.StartsWith("Acc_") ? Gear(gun) : AssetDatabase.LoadAssetAtPath<GameObject>($"{GunModels}/{gun}.fbx");
            if (gun != null && model == null && !gun.StartsWith("Acc_"))
                Missing($"{GunModels}/{gun}.fbx, {asset} carries {spare} for now");
            if (gun != null && model == null)
                model = Asset<GameObject>($"{GunModels}/{spare}.fbx");

            // the base prefab always starts from the scavenger, so a second run gives the same result
            Call("EnemyPrefab", asset, "scrap_pistol", scale, 1.55f * scale, look, extras);
            Edit(asset, root =>
            {
                var avatar = new SerializedObject(root.GetComponent<EnemyAvatar>());
                avatar.FindProperty("weaponModel").objectReferenceValue = model;
                avatar.FindProperty("runSpeed").floatValue = runSpeed;
                avatar.ApplyModifiedPropertiesWithoutUndo();

                GearPart[] worn = gear.Where(g => g != null).ToArray();
                if (worn.Length > 0)
                    Field(Ensure<IndustrialGear>(root), "parts", worn);
            });
        }

        static void Ability<T>(string asset, params (string field, object value)[] values) where T : Component =>
            Edit(asset, root =>
            {
                T ability = Ensure<T>(root);
                foreach ((string field, object value) in values)
                    if (value != null)
                        Field(ability, field, value);
            });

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

        static GameObject Gear(string model)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{GearModels}/{model}.fbx");
            if (asset == null)
                Missing($"{GearModels}/{model}.fbx, blocks take its place");
            return asset;
        }

        static void Missing(string what)
        {
            missing++;
            Debug.LogWarning("Industrial enemies: missing " + what);
        }
    }
}
