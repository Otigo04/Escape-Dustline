using System.Collections.Generic;
using System.IO;
using System.Linq;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Dustline.Tests
{
    // The built scene of Hollow Mine (Dustline > Build Hollow Mine). Skipped as long as it was never built.
    public class MineSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Mine.unity";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(MineNavCheck.Run()));

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(MineLayout.Containers.Length, All<LootContainer>().Length, "containers");
                Assert.AreEqual(MineLayout.Squads.Length, All<SquadBrain>().Length, "squads");
                Assert.AreEqual(MineLayout.Squads.Sum(s => s.Members.Sum(m => m.Count)), All<RangedEnemy>().Length, "enemies");
                CollectionAssert.AreEquivalent(MineLayout.Exits.Select(e => e.Name), All<ExtractionZone>().Select(e => e.DisplayName));
                Assert.AreEqual(1, All<RaidVariants>().Length, "rolls the variants and the start");
                Assert.AreEqual(1, All<MineAmbience>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(MineLayout.Flat(player), MineLayout.PlayerStarts[0]), 0.1f);
            });
        }

        // what boss and events look for
        [Test]
        public void ArenaRocks_Lift_AndCrystals_AreThere()
        {
            InScene(() =>
            {
                for (int i = 0; i < MinePlan.ArenaRocks.Length; i++)
                {
                    GameObject rock = GameObject.Find("Arena Rock " + i);
                    Assert.IsNotNull(rock, "Arena Rock " + i);
                    Assert.Less(Vector3.Distance(rock.transform.position, MinePlan.ArenaRocks[i]), 0.1f);
                    Assert.IsNotEmpty(rock.GetComponentsInChildren<Collider>());
                }
                Transform lift = GameObject.Find(MineLift.Model).transform;
                Transform cage = lift.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == MineLift.Cage);
                Assert.IsNotNull(cage);
                foreach (Transform t in lift.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject) & (int)StaticEditorFlags.BatchingStatic, t.name);
                Assert.IsTrue(All<MeshRenderer>().Any(r => r.sharedMaterial != null && r.sharedMaterial.name.Contains("crystal") && r.sharedMaterial.IsKeywordEnabled("_EMISSION")));
            });
        }

        [Test]
        public void Enemies_StandOnTheGround_NotInAnything()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var bad = new List<string>();
                foreach (RangedEnemy enemy in All<RangedEnemy>())
                {
                    Vector3 at = enemy.transform.position;
                    if (Mathf.Abs(at.y - 1.1f * enemy.transform.lossyScale.y) > 0.03f)
                        bad.Add($"{enemy.name} at height {at.y:F2}");
                    foreach (Collider other in Physics.OverlapSphere(new Vector3(at.x, 1.1f, at.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                        if (other.GetComponentInParent<RangedEnemy>() == null)
                            bad.Add($"{enemy.name} at {at} in {other.name}");
                }
                Assert.IsEmpty(bad, string.Join("\n", bad));
            });
        }

        // a mesh takes only a few lamps at once
        [Test]
        public void GroundAndRock_AreInChunks()
        {
            InScene(() =>
            {
                foreach (MeshRenderer r in All<MeshRenderer>().Where(r => r.name.StartsWith("Ground ") || r.name.StartsWith("Chunk ")))
                    Assert.LessOrEqual(Mathf.Max(r.bounds.size.x, r.bounds.size.z), 36f, r.name);
            });
        }

        static T[] All<T>() where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("Raid_Mine.unity does not exist yet, run Dustline > Build Hollow Mine");
        }

        static void InScene(System.Action check)
        {
            NeedsScene();
            string previous = SceneManager.GetActiveScene().path;
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            try
            {
                check();
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous) && previous != ScenePath)
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }
    }
}
