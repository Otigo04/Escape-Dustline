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
    // The built scene of Harvest Fields (Dustline > Build Harvest Fields). Skipped as long as it was never built.
    public class HarvestSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Harvest.unity";
        const string Level = "Harvest Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable()
        {
            InScene(() => Assert.IsEmpty(HarvestNavCheck.Run()));
        }

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(HarvestLayout.Containers.Length, All<LootContainer>().Length, "containers");
                Assert.AreEqual(HarvestLayout.Squads.Length, All<SquadBrain>().Length, "squads");
                Assert.AreEqual(HarvestLayout.Squads.Sum(s => s.Members.Sum(m => m.Count)), All<RangedEnemy>().Length, "enemies");
                CollectionAssert.AreEquivalent(HarvestLayout.Exits.Select(e => e.Name), All<ExtractionZone>().Select(e => e.DisplayName));
                Assert.AreEqual(1, All<RaidVariants>().Length, "rolls the variants and the start");
                Assert.AreEqual(1, All<HarvestAmbience>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(new Vector2(player.x, player.z), HarvestLayout.PlayerStarts[0]), 0.1f);
            });
        }

        [Test]
        public void Containers_StandInNothing_AndOnTheFloor()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var bad = new List<string>();
                foreach (LootContainer container in All<LootContainer>())
                {
                    float low = container.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y);
                    if (low < -0.011f || low > 0.051f)
                        bad.Add($"{container.name} at {container.transform.position} stands at {low:F3}");
                    var box = container.GetComponentInChildren<BoxCollider>();
                    Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) * 0.5f;
                    foreach (Collider other in Physics.OverlapBox(box.bounds.center, half, box.transform.rotation, ~0, QueryTriggerInteraction.Ignore))
                        if (other != box && Physics.ComputePenetration(box, box.transform.position, box.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float deep) && deep > 0.05f)
                            bad.Add($"{container.name} at {container.transform.position} {deep:F2} m in {other.name}");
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
                    if (Mathf.Abs(at.y - 1.1f * enemy.transform.lossyScale.y) > 0.03f)
                        bad.Add($"{enemy.name} at height {at.y:F2}");
                    foreach (Collider other in Physics.OverlapSphere(new Vector3(at.x, 1.1f, at.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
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
                foreach (HarvestLayout.Structure s in HarvestLayout.Structures)
                {
                    Transform building = buildings.Find(s.Id);
                    Assert.IsNotNull(building, s.Id);
                    if (!s.Enterable)
                        continue;
                    Assert.IsNotNull(building.GetComponent<BuildingCutaway>(), s.Id);
                    // the tent is open in front and behind
                    foreach (string part in s.Model == "FestivalTent" ? new[] { "Deco_Roof", "Wall_Left", "Wall_Right" } : new[] { "Deco_Roof", "Wall_Front", "Wall_Back", "Wall_Left", "Wall_Right" })
                        Assert.IsNotNull(building.Find(part), $"{s.Id} {part}");
                }
            });
        }

        [Test]
        public void ThePivotArm_TurnsAlone()
        {
            InScene(() =>
            {
                Transform arm = GameObject.Find(Level).transform.Find(HarvestAmbience.PivotArm);
                Assert.IsNotNull(arm);
                Assert.Less(Vector3.Distance(arm.position, HarvestLayout.PivotCenter), 0.1f);
                Assert.IsEmpty(arm.GetComponentsInChildren<Collider>(true));
                foreach (Transform t in arm.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject), t.name);
                // the model lies along +z
                foreach (Renderer r in arm.GetComponentsInChildren<Renderer>())
                    Assert.Greater(Vector3.Dot(r.bounds.center - arm.position, arm.forward), -1f, r.name);
            });
        }

        [Test]
        public void TheFair_HasItsMovingParts()
        {
            InScene(() =>
            {
                Assert.AreEqual(1, All<FairLife>().Length);
                Transform[] parts = GameObject.Find(Level).GetComponentsInChildren<Transform>(true).Where(t => FairLife.IsPart(t.name) && InRide(t)).ToArray();
                Assert.AreEqual(1, parts.Count(t => t.name == FairLife.Wheel), "wheel");
                Assert.AreEqual(8, parts.Count(t => t.name.StartsWith(FairLife.Cabin)), "cabins");
                Assert.AreEqual(1, parts.Count(t => t.name == FairLife.Spin), "carousel");
                Assert.AreEqual(3, parts.Count(t => t.name == FairLife.Bulbs), "bulbs");
                foreach (Transform t in parts.SelectMany(p => p.GetComponentsInChildren<Transform>(true)))
                    Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject), t.name);
            });
        }

        static bool InRide(Transform t)
        {
            for (t = t.parent; t != null; t = t.parent)
                if (FairLife.IsRide(t.name))
                    return true;
            return false;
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
            foreach (string file in Directory.GetFiles("Assets/_Project/Art/Models/Harvest", "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Harvest Fields first");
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
