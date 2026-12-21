using System.IO;
using System.Linq;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    // The built scene of the Industrial Zone (Dustline > Build Industrial). Skipped as long as it was never built.
    public class IndustrialSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Industrial.unity";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable_OnItsOwnFloor()
        {
            InScene(() => Assert.IsTrue(IndustrialNavCheck.Run(out string report), report));
        }

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(IndustrialLayout.Containers.Length, Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Include).Length, "containers");
                Assert.AreEqual(IndustrialLayout.Squads.Length, Object.FindObjectsByType<SquadBrain>(FindObjectsInactive.Include).Length, "squads");
                Assert.AreEqual(IndustrialLayout.Squads.Sum(s => s.Members.Sum(m => m.Count)), Object.FindObjectsByType<RangedEnemy>(FindObjectsInactive.Include).Length, "enemies");
                ExtractionZone[] exits = Object.FindObjectsByType<ExtractionZone>(FindObjectsInactive.Include);
                CollectionAssert.AreEquivalent(IndustrialLayout.Exits.Select(e => e.Name), exits.Select(e => e.DisplayName));
                Assert.AreEqual(1, Object.FindObjectsByType<FloorTracker>(FindObjectsInactive.Include).Length, "floor trackers");
            });
        }

        // design 4.8: at most 1 cm below its floor and 3 cm above it
        [Test]
        public void NothingSinksIntoAFloor()
        {
            InScene(() =>
            {
                foreach (LootContainer container in Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Include))
                {
                    float low = container.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
                    AssertOnAFloor(low, container.name + " at " + container.transform.position);
                }
                foreach (RangedEnemy enemy in Object.FindObjectsByType<RangedEnemy>(FindObjectsInactive.Include))
                    AssertOnAFloor(enemy.transform.position.y - 1.1f * enemy.transform.lossyScale.y, enemy.name);
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
                    if (r.name.StartsWith("Piece ") && !r.name.EndsWith("Glow"))
                        AssertOnAFloor(r.bounds.min.y, r.name);
                foreach (BoxCollider deck in Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Exclude))
                    if (deck.name.StartsWith("Deck_L"))
                        Assert.AreEqual(IndustrialLayout.StoreyHeight * (deck.name[6] - '0'), deck.bounds.max.y, 0.001f, deck.name);
            });
        }

        // crates used to stand in walls, rails and desks
        [Test]
        public void Containers_StandInNothing()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var bad = new System.Collections.Generic.List<string>();
                foreach (LootContainer container in Object.FindObjectsByType<LootContainer>(FindObjectsInactive.Exclude))
                {
                    var box = container.GetComponentInChildren<BoxCollider>();
                    Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f;
                    foreach (Collider other in Physics.OverlapBox(box.bounds.center, half, box.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (other != box && Physics.ComputePenetration(box, box.transform.position, box.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float deep) && deep > 0.05f)
                            bad.Add($"{container.name} at {container.transform.position} {deep:F2} m in {other.name}");
                }
                Assert.IsEmpty(bad, string.Join("\n", bad));
            });
        }

        static void AssertOnAFloor(float low, string what)
        {
            float floor = Mathf.Round(low / IndustrialLayout.StoreyHeight) * IndustrialLayout.StoreyHeight;
            Assert.That(low - floor, Is.InRange(-0.0101f, 0.0301f), what);
        }

        [Test]
        public void EveryBuilding_HasItsFloorsAndARoof()
        {
            InScene(() =>
            {
                Transform buildings = GameObject.Find("Industrial Level").transform.Find("Buildings");
                foreach (IndustrialLayout.Building b in IndustrialLayout.Buildings.Where(b => b.Id != "cooling_tower_a"))
                {
                    Transform building = buildings.Find(b.Id);
                    Assert.IsNotNull(building, b.Id);
                    Assert.IsNotNull(building.GetComponent<StoreyBuilding>(), b.Id);
                    for (int floor = 0; floor < b.Storeys; floor++)
                    {
                        Transform level = building.Find("L" + floor);
                        Assert.IsNotNull(level, $"{b.Id} L{floor}");
                        foreach (string side in new[] { "Wall_N", "Wall_E", "Wall_S", "Wall_W" })
                            Assert.IsNotNull(level.Find(side), $"{b.Id} L{floor} {side}");
                    }
                    Assert.Greater(building.Find("Roof").GetComponentsInChildren<Renderer>().Length, 0, b.Id + " roof");
                }
            });
        }

        // the OcclusionFader does not touch a wide renderer that has no FadeGroup, it would hide the player for good
        [Test]
        public void NothingWide_StandsWithoutAFadeGroup()
        {
            InScene(() =>
            {
                foreach (MeshRenderer r in GameObject.Find("Industrial Level").GetComponentsInChildren<MeshRenderer>())
                {
                    if (new[] { "Chunk ", "Ground", "Floor", "Forest", "Light_" }.Any(r.name.StartsWith) || r.GetComponentInParent<StoreyBuilding>() != null)
                        continue;
                    if (Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 14f)
                        Assert.IsNotNull(r.GetComponentInParent<CameraRig.FadeGroup>(), r.name);
                }
            });
        }

        [Test]
        public void NoGeneratedFile_IsOver50MB()
        {
            const string folder = "Assets/_Project/Art/Models/Industrial";
            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 50L * 1024 * 1024, file);
        }

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Industrial first");
        }

        static void InScene(System.Action check)
        {
            NeedsScene();
            // opening the map would throw away unsaved work in the open scene
            if (EditorSceneManager.GetActiveScene().isDirty)
                Assert.Inconclusive("save the open scene first");

            string previous = EditorSceneManager.GetActiveScene().path;
            try
            {
                if (previous != ScenePath)
                    EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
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
