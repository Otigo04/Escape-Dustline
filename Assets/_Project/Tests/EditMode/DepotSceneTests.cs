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

namespace Dustline.Tests
{
    // The built scene of Tungelheim Depot (Dustline > Build Tungelheim Depot). Skipped as long as it was never built.
    public class DepotSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Depot.unity";
        const string Level = "Depot Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(DepotNavCheck.Run()));

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(DepotLayout.Containers.Length, All<LootContainer>().Length, "containers");
                Assert.AreEqual(DepotLayout.Squads.Length, All<SquadBrain>().Length, "squads");
                Assert.AreEqual(DepotLayout.Squads.Sum(s => s.Members.Sum(m => m.Count)), All<RangedEnemy>().Length, "enemies");
                CollectionAssert.AreEquivalent(DepotLayout.Exits.Select(e => e.Name), All<ExtractionZone>().Select(e => e.DisplayName));
                Assert.AreEqual(1, All<RaidVariants>().Length, "rolls the variants and the start");
                Assert.AreEqual(1, All<DepotAmbience>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(new Vector2(player.x, player.z), DepotLayout.PlayerStarts[0]), 0.1f);
            });
        }

        [Test]
        public void Containers_StandOnWhatIsUnderThem()
        {
            InScene(() =>
            {
                var bad = new List<string>();
                foreach (LootContainer container in All<LootContainer>())
                {
                    Vector3 at = container.transform.position;
                    float low = container.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y) - DepotLayout.HeightAt(at.x, at.z);
                    if (low < -0.011f || low > 0.051f)
                        bad.Add($"{container.name} at {at} stands {low:F3} off its floor");
                }
                Assert.IsEmpty(bad, string.Join("\n", bad));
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
                    float floor = DepotLayout.HeightAt(at.x, at.z);
                    if (Mathf.Abs(at.y - floor - 1.1f * enemy.transform.lossyScale.y) > 0.03f)
                        bad.Add($"{enemy.name} at height {at.y:F2}");
                    foreach (Collider other in Physics.OverlapSphere(new Vector3(at.x, floor + 1.1f, at.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                        if (other.GetComponentInParent<RangedEnemy>() == null)
                            bad.Add($"{enemy.name} at {at} in {other.name}");
                }
                Assert.IsEmpty(bad, string.Join("\n", bad));
            });
        }

        [Test]
        public void Buildings_CanBeLookedInto()
        {
            InScene(() =>
            {
                Transform buildings = GameObject.Find(Level).transform.Find("Buildings");
                foreach (DepotLayout.Structure s in DepotLayout.Structures)
                {
                    Transform building = buildings.Find(s.Id == "station" ? s.Model : s.Id);
                    Assert.IsNotNull(building, s.Id);
                    if (!s.Enterable)
                        continue;
                    Assert.IsNotNull(building.GetComponent<BuildingCutaway>(), s.Id);
                    Assert.IsNotNull(building.Find("Deco_Roof"), s.Id + " roof");
                }
            });
        }

        // DepotDirector finds these by name; what it moves must be neither static nor in the NavMesh
        [Test]
        public void WhatTheTrainsUse_IsThereAndMovable()
        {
            InScene(() =>
            {
                Assert.AreEqual(8, DepotParts.All("Depot_Barrier").Count, "barriers");
                Assert.AreEqual(4, DepotParts.All("Depot_Bell").Count, "bells");
                Assert.AreEqual(DepotPlan.Stalls, DepotParts.All("Depot_Roundhouse_Stall").Count, "stalls");
                Assert.AreEqual(1, DepotParts.All("Depot_Turntable").Count);
                Assert.AreEqual(1, DepotParts.All("Depot_Board").Count);
                Assert.AreEqual(1, DepotParts.All("Depot_Station").Count);
                Assert.IsNotEmpty(DepotParts.All("Depot_Signal"));

                foreach (Transform stall in DepotParts.All("Depot_Roundhouse_Stall"))
                    foreach (string part in new[] { "Anim_Door_L", "Anim_Door_R", "Light_Gate", "Number" })
                        Assert.IsTrue(stall.GetComponentsInChildren<Transform>(true).Any(t => t.name == part), $"{stall.position} {part}");
                foreach (Transform board in DepotParts.All("Depot_Board"))
                    Assert.AreEqual(12, board.GetComponentsInChildren<Transform>(true).Count(t => t.name.StartsWith("Flap_")));
                foreach (Transform t in GameObject.Find(Level).GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Anim_"))
                        foreach (Transform part in t.GetComponentsInChildren<Transform>(true))
                            Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(part.gameObject), $"{t.parent.name} {part.name}");
            });
        }

        [Test]
        public void TheWagonsOfTheYard_CanBeMoved()
        {
            InScene(() =>
            {
                Transform yard = GameObject.Find(Level).transform.Find("Yard Wagons");
                Assert.AreEqual(DepotLayout.Wagons.Length, yard.childCount);
                foreach (Transform wagon in yard)
                {
                    Assert.AreEqual(DepotPlan.RailTop, wagon.position.y, 0.001f, wagon.name);
                    foreach (Transform t in wagon.GetComponentsInChildren<Transform>(true))
                        Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject), wagon.name + " " + t.name);
                    foreach (Collider c in wagon.GetComponentsInChildren<Collider>(true))
                    {
                        // this assembly does not know the NavMeshModifier
                        Component modifier = c.GetComponent("NavMeshModifier");
                        Assert.IsNotNull(modifier, wagon.name + " " + c.name);
                        Assert.IsTrue(new SerializedObject(modifier).FindProperty("m_IgnoreFromBuild").boolValue, wagon.name + " " + c.name);
                    }
                }
            });
        }

        // the OcclusionFader does not touch a wide renderer that has no FadeGroup, it would hide the player for good
        [Test]
        public void NothingWide_StandsWithoutAFadeGroup()
        {
            InScene(() =>
            {
                foreach (MeshRenderer r in GameObject.Find(Level).GetComponentsInChildren<MeshRenderer>())
                {
                    if (new[] { "Chunk ", "Ground", "Floor", "Forest", "Light_" }.Any(r.name.StartsWith) || r.bounds.size.y < 1f)
                        continue;
                    if (Mathf.Max(r.bounds.size.x, r.bounds.size.z) > 14f)
                        Assert.IsNotNull(r.GetComponentInParent<CameraRig.FadeGroup>(), r.name);
                }
            });
        }

        [Test]
        public void NoGeneratedFile_IsOver60MB()
        {
            NeedsScene();
            foreach (string file in Directory.GetFiles(DepotKit.Folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        [Test]
        public void Content_HasEveryModel()
        {
            DepotContent content = DepotContent.Load();
            if (content == null)
                Assert.Ignore("run Dustline > Build Depot Content first");
            Assert.IsEmpty(content.Missing());
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Tungelheim Depot first");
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
