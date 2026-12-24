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
    // The built scene of Kestrel Quarry (Dustline > Build Kestrel Quarry). Skipped as long as it was never built.
    public class QuarrySceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Quarry.unity";
        const string Level = "Quarry Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(QuarryNavCheck.Run()));

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(QuarryLayout.Containers.Length, All<LootContainer>().Length, "containers");
                Assert.AreEqual(QuarryLayout.Squads.Length, All<SquadBrain>().Length, "squads");
                Assert.AreEqual(QuarryLayout.Squads.Sum(s => s.Members.Sum(m => m.Count)), All<RangedEnemy>().Length, "enemies");
                CollectionAssert.AreEquivalent(QuarryLayout.Exits.Select(e => e.Name), All<ExtractionZone>().Select(e => e.DisplayName));
                Assert.AreEqual(1, All<RaidVariants>().Length, "rolls the variants and the start");
                Assert.AreEqual(1, All<QuarryAmbience>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(QuarryLayout.Flat(player), QuarryLayout.PlayerStarts[0]), 0.1f);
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
                    float low = container.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y) - QuarryPlan.GroundAt(at.x, at.z) - (QuarryLayout.Structures.Any(b => b.InRoom(new Vector2(at.x, at.z))) ? MapFloor.Top : 0f);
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
                    float floor = QuarryPlan.GroundAt(at.x, at.z);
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
                foreach (QuarryLayout.Structure s in QuarryLayout.Structures)
                {
                    Transform building = buildings.Find(s.Model);
                    Assert.IsNotNull(building, s.Id);
                    if (!s.Enterable)
                        continue;
                    Assert.IsNotNull(building.GetComponent<BuildingCutaway>(), s.Id);
                    Assert.IsNotNull(building.Find("Deco_Roof"), s.Id + " roof");
                }
            });
        }

        // what the director finds by name and moves or switches is neither static nor merged
        [Test]
        public void WhatTheGameSwitchesAndTurns_IsThere()
        {
            InScene(() =>
            {
                Transform[] all = GameObject.Find(Level).GetComponentsInChildren<Transform>(true);
                foreach (string part in new[] { "Anim_Jaw", "Light_Warn", "Light_Siren", LakeDrain.WaterName, LakeDrain.DeepName })
                {
                    Transform[] found = all.Where(t => t.name.StartsWith(part)).ToArray();
                    Assert.IsNotEmpty(found, part);
                    foreach (Transform t in found.SelectMany(f => f.GetComponentsInChildren<Transform>(true)))
                        Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject) & (int)StaticEditorFlags.BatchingStatic, $"{t.parent.name} {t.name}");
                }
                foreach (string part in new[] { LakeDrain.WaterName, LakeDrain.DeepName })
                    Assert.Less(Vector2.Distance(QuarryLayout.Flat(all.First(t => t.name == part).position), QuarryPlan.LakeCenter), 0.1f, part);
                Assert.IsNotEmpty(all.First(t => t.name == LakeDrain.DeepName).GetComponentsInChildren<Collider>());
                Assert.AreEqual(QuarryLayout.ArenaRocks.Length, All<ArenaRock>().Length);
            });
        }

        // feet find the ground of the plan on every level and on the way up
        [Test]
        public void TheGround_CarriesAtItsHeight()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var spots = new List<Vector3>(QuarryLayout.HaulRoad);
                spots.AddRange(QuarryPlan.Ramps.Select(r => Vector3.Lerp(r.From, r.To, 0.5f)));
                spots.AddRange(QuarryPlan.Ramps.Select(r => Vector3.Lerp(r.From, r.To, 0.06f)));
                var bad = new List<string>();
                foreach (Vector3 p in spots)
                    if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - QuarryPlan.GroundAt(p.x, p.z)) > 0.12f)
                        bad.Add($"{p}: {(hit.collider != null ? hit.collider.name + " at " + hit.point.y : "nothing")}");
                Assert.IsEmpty(bad, string.Join("\n", bad));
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
                    if (!r.enabled || new[] { "Chunk ", "Ground", "Floor", "Light_" }.Any(r.name.StartsWith) || MapBorder.IsFarRow(r) || r.bounds.size.y < 1f)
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
            foreach (string file in Directory.GetFiles(QuarryKit.Folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        [Test]
        public void Content_HasEveryModel()
        {
            QuarryContent content = QuarryContent.Load();
            if (content == null)
                Assert.Ignore("run Dustline > Build Quarry Content first");
            Assert.IsEmpty(content.Missing());
            // the game turns the models and their moving parts itself
            foreach (GameObject prefab in content.prefabs)
                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                    if (t == prefab.transform || t.name.StartsWith("Anim_"))
                        Assert.Less(Quaternion.Angle(Quaternion.identity, t.localRotation), 0.1f, prefab.name + " " + t.name);
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Kestrel Quarry first");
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
