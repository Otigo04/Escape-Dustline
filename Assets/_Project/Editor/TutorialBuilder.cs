using System.Collections.Generic;
using Dustline.Combat;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.EditorTools
{
    // Puts the guided first raid into Raid_Tutorial.unity: an object "Tutorial" with three crates (ruin and guard post) and one
    // weak pistol raider. Run again after moving the ruin or the watchtower; the old object is replaced.
    public static class TutorialBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Tutorial.unity";
        const string EnemyPath = "Assets/_Project/ScriptableObjects/Enemies/Enemy_Tutorial.asset";
        const string WeaponPath = "Assets/_Project/ScriptableObjects/Weapons/Weapon_Tutorial.asset";

        static readonly Vector2 RuinSpot = new Vector2(3.5f, -12.5f);
        static readonly Vector2[] PostSpots = { new Vector2(12.6f, -13f), new Vector2(13.4f, -17f) };
        static readonly Vector2 EnemySpot = new Vector2(12.5f, -3f);

        [MenuItem("Dustline/Build Tutorial")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);

            GameObject containers = null, enemies = null, loot = null, exit = null, old = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                switch (root.name)
                {
                    case "Containers": containers = root; break;
                    case "Enemies": enemies = root; break;
                    case "Loot": loot = root; break;
                    case "Extraction Zone": exit = root; break;
                    case "Tutorial": old = root; break;
                }
            }

            if (containers == null || enemies == null || exit == null)
            {
                Debug.LogError("Tutorial: the raid scene misses Containers, Enemies or Extraction Zone.");
                return;
            }

            if (old != null)
                Object.DestroyImmediate(old);

            var tutorial = new GameObject("Tutorial");
            var director = tutorial.AddComponent<TutorialDirector>();
            var content = new GameObject("Content");
            content.transform.SetParent(tutorial.transform, false);

            LootContainer ruin = CopyContainer(containers, "SupplyCrate", RuinSpot, content.transform, "Tutorial Ruin Crate");
            var post = new[]
            {
                CopyContainer(containers, "MedicalBox", PostSpots[0], content.transform, "Tutorial Post Box"),
                CopyContainer(containers, "Toolbox", PostSpots[1], content.transform, "Tutorial Post Toolbox")
            };

            RangedEnemy source = null;
            foreach (RangedEnemy candidate in enemies.GetComponentsInChildren<RangedEnemy>(true))
                if (candidate.Definition != null && candidate.Definition.Rank == EnemyRank.Scavenger)
                {
                    source = candidate;
                    break;
                }

            GameObject raider = Object.Instantiate(source.gameObject, content.transform);
            raider.name = "Tutorial Raider";
            raider.transform.position = new Vector3(EnemySpot.x, source.transform.position.y, EnemySpot.y);
            raider.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var enemy = raider.GetComponent<RangedEnemy>();
            var serialized = new SerializedObject(enemy);
            serialized.FindProperty("definition").objectReferenceValue = TutorialEnemy(source.Definition);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var normal = new List<GameObject> { containers, enemies };
            if (loot != null)
                normal.Add(loot);
            director.Configure(normal.ToArray(), content, ruin, post, enemy, exit.GetComponent<ExtractionZone>());
            content.SetActive(false);

            EditorUtility.SetDirty(director);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Tutorial built.");
        }

        static LootContainer CopyContainer(GameObject containers, string definition, Vector2 spot, Transform parent, string name)
        {
            foreach (LootContainer c in containers.GetComponentsInChildren<LootContainer>(true))
            {
                if (c.Definition == null || !c.Definition.name.EndsWith(definition))
                    continue;

                GameObject copy = Object.Instantiate(c.gameObject, parent);
                copy.name = name;
                copy.transform.position = new Vector3(spot.x, c.transform.position.y, spot.y);
                return copy.GetComponent<LootContainer>();
            }

            Debug.LogError($"Tutorial: no container of the kind {definition} in the scene.");
            return null;
        }

        // A slower, weaker scavenger, so the very first fight is easy.
        static EnemyDefinition TutorialEnemy(EnemyDefinition source)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(WeaponPath);
            if (weapon == null)
            {
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.Weapon), WeaponPath);
                weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(WeaponPath);
            }

            Set(weapon, ("damage", 4f), ("fireInterval", 2.2f), ("spreadDegrees", 9f), ("projectileSpeed", 10f));

            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyPath);
            if (enemy == null)
            {
                AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), EnemyPath);
                enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(EnemyPath);
            }

            Set(enemy, ("maxHealth", 30f), ("moveSpeed", 2f), ("detectionRange", 12f), ("windupSeconds", 0.9f));
            var serialized = new SerializedObject(enemy);
            serialized.FindProperty("weapon").objectReferenceValue = weapon;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            return enemy;
        }

        static void Set(Object asset, params (string name, float value)[] values)
        {
            var serialized = new SerializedObject(asset);
            foreach (var (name, value) in values)
                serialized.FindProperty(name).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
