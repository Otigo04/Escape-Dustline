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

        const string Surroundings = "Tutorial Surroundings";
        const string EdgeMeshes = "Assets/_Project/Art/Models/Environment/TutorialEdge.asset";
        const string EdgeTexture = "Assets/_Project/Art/Materials/Tutorial/TutorialEdge.png", EdgeMaterial = "Assets/_Project/Art/Materials/Tutorial/TutorialEdge.mat";
        // lower ones he steps onto, that looks right
        const float LeastRock = 0.24f;

        [MenuItem("Dustline/Build Tutorial")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);

            GameObject containers = null, enemies = null, loot = null, exit = null, old = null, around = null, scenery = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                switch (root.name)
                {
                    case "Containers": containers = root; break;
                    case "Enemies": enemies = root; break;
                    case "Loot": loot = root; break;
                    case "Extraction Zone": exit = root; break;
                    case "Tutorial": old = root; break;
                    case Surroundings: around = root; break;
                    case "Raid Environment": scenery = root; break;
                }
            }

            if (containers == null || enemies == null || exit == null)
            {
                Debug.LogError("Tutorial: the raid scene misses Containers, Enemies or Extraction Zone.");
                return;
            }

            if (old != null)
                Object.DestroyImmediate(old);

            if (around != null)
                Object.DestroyImmediate(around);
            BuildSurroundings(scenery);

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

        // The map itself stays as it was. New are the bushes in front of the woods, right where the invisible walls are, and
        // the colliders of the rocks: the model of the surroundings came without any.
        static void BuildSurroundings(GameObject scenery)
        {
            Transform root = new GameObject(Surroundings).transform;
            SuburbsMeshStore meshes = SuburbsAssetStore.Create(EdgeMeshes);
            SuburbsPalette.Begin(EdgeTexture, EdgeMaterial);
            MapEdgeBuilder.Plant(root, MapEdges.Tutorial, new MapEdgeBuilder.Colors(0x3C6328, 0x4E7B32, 0x67953F, 0x6E6A61, 0x8A857A, 0xA39D90), m => SuburbsAssetStore.Add(meshes, m));
            SuburbsPalette.End();

            if (scenery == null)
            {
                Debug.LogError("Tutorial: the scene misses Raid Environment, its rocks get no colliders.");
                return;
            }
            Transform solid = new GameObject("Rocks").transform;
            solid.SetParent(root, false);
            foreach (MeshRenderer rock in scenery.GetComponentsInChildren<MeshRenderer>(true))
            {
                Bounds b = rock.bounds;
                // behind the walls nobody gets to them
                if (!rock.name.StartsWith("Raid_Rock") || b.max.y < LeastRock || Mathf.Max(Mathf.Abs(b.center.x) - b.extents.x, Mathf.Abs(b.center.z) - b.extents.z) > MapEdges.TutorialHalf)
                    continue;
                // two boxes, one of them turned: eight corners fit a rock better than four
                foreach (float turn in new[] { 0f, 45f })
                {
                    var box = new GameObject("COL_" + rock.name);
                    box.transform.SetParent(solid, false);
                    box.transform.SetPositionAndRotation(new Vector3(b.center.x, b.max.y * 0.5f, b.center.z), Quaternion.Euler(0f, turn, 0f));
                    box.AddComponent<BoxCollider>().size = new Vector3(b.size.x * 0.66f, b.max.y, b.size.z * 0.66f);
                }
            }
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
