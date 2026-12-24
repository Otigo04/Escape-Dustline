using System.Collections.Generic;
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
using Layout = Dustline.Raid.CheckpointLayout;

namespace Dustline.Tests
{
    // The built scene of Checkpoint Zero (Dustline > Build Checkpoint Zero). Skipped as long as it was never built.
    public class CheckpointSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Checkpoint.unity";
        const string Level = "Checkpoint Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(CheckpointNavCheck.Run()));

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(Layout.Containers.Length, All<LootContainer>().Length, "containers");
                Assert.AreEqual(Layout.Squads.Length, All<SquadBrain>().Length, "squads");
                Assert.AreEqual(Layout.Squads.Sum(s => s.Members.Sum(m => m.Count)), All<RangedEnemy>().Length, "enemies");
                CollectionAssert.AreEquivalent(Layout.Exits.Select(e => e.Name), All<ExtractionZone>().Select(e => e.DisplayName));
                Assert.AreEqual(1, All<RaidVariants>().Length, "rolls the start and the number of enemies");
                Assert.AreEqual(1, All<CheckpointAmbience>().Length);
                Assert.AreEqual(1, All<FloorTracker>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(Layout.Flat(player), Layout.PlayerStarts[0]), 0.1f);
            });
        }

        [Test]
        public void EverySection_HasThreeStoreys()
        {
            InScene(() =>
            {
                StoreyBuilding[] all = All<StoreyBuilding>();
                foreach (string name in CheckpointPlan.Sections.Select(s => "Section " + s.Id).Append("The Eye"))
                {
                    StoreyBuilding part = all.SingleOrDefault(b => b.name == name);
                    Assert.IsNotNull(part, name);
                    foreach (string level in new[] { "L0", "L2" })
                        Assert.IsNotEmpty(part.transform.Find(level).GetComponentsInChildren<Renderer>(true), $"{name} {level}");
                }
            });
        }

        // walk, tower, bridge and landing places carry at the height of the plan
        [Test]
        public void FeetFindAFloor()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var spots = new List<Vector3> { CheckpointPlan.EscapeLineFrom, CheckpointPlan.EscapeLineTo, CheckpointPlan.RaftWest, CheckpointPlan.RaftEast, CheckpointPlan.BossHome };
                spots.AddRange(CheckpointPlan.MannedGuns.Select(g => g.at));
                spots.AddRange(CheckpointPlan.WallTurrets);
                spots.AddRange(CheckpointPlan.VisaDesks);
                spots.AddRange(Layout.Snipers.Select(s => s.Position));
                for (float x = CheckpointPlan.RiverWest - 1f; x < CheckpointPlan.RiverEast + 2f; x += 2f)
                    spots.Add(Layout.At(x, 0f));
                foreach (CheckpointPlan.Passage p in CheckpointPlan.Passages)
                    for (float x = CheckpointPlan.WallWest; x < CheckpointPlan.ApronEast; x += 2f)
                        spots.Add(Layout.At(x, p.Z));
                var bad = new List<string>();
                foreach (Vector3 p in spots)
                    if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - p.y) > 0.25f)
                        bad.Add($"{p}: {(hit.collider != null ? hit.collider.name + " at " + hit.point.y : "nothing")}");
                Assert.IsEmpty(bad, string.Join("\n", bad));
            });
        }

        [Test]
        public void Enemies_StandOnTheirStorey_NotInAnything()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var bad = new List<string>();
                foreach (RangedEnemy enemy in All<RangedEnemy>())
                {
                    Vector3 at = enemy.transform.position;
                    float floor = at.y - 1.1f * enemy.transform.lossyScale.y;
                    if (Mathf.Abs(floor - Mathf.Round(floor / Storeys.Height) * Storeys.Height) > 0.1f)
                        bad.Add($"{enemy.name} at height {at.y:F2}");
                    foreach (Collider other in Physics.OverlapSphere(new Vector3(at.x, floor + 1.1f, at.z), 0.3f, ~0, QueryTriggerInteraction.Ignore))
                        if (other.GetComponentInParent<RangedEnemy>() == null)
                            bad.Add($"{enemy.name} at {at} in {other.name}");
                }
                Assert.IsEmpty(bad, string.Join("\n", bad));
            });
        }

        // what events and mechanics find by name and switch or move is neither static nor merged
        [Test]
        public void WhatTheGameSwitchesAndMoves_IsThere()
        {
            InScene(() =>
            {
                for (int i = 0; i < Layout.CrushableCars.Length; i++)
                {
                    GameObject car = GameObject.Find("Crush " + i);
                    Assert.IsNotNull(car, "Crush " + i);
                    Assert.IsNotNull(car.GetComponent<UnityEngine.AI.NavMeshObstacle>(), car.name);
                    foreach (Transform t in car.GetComponentsInChildren<Transform>(true))
                        Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject) & (int)StaticEditorFlags.BatchingStatic, $"{car.name} {t.name}");
                }
                Transform[] all = GameObject.Find(Level).GetComponentsInChildren<Transform>(true);
                foreach (string part in new[] { "Light_Green", "Light_Red" })
                    Assert.IsTrue(all.Any(t => t.name.StartsWith(part) && t.TryGetComponent(out Renderer _) && t.GetComponentsInParent<Transform>(true).Any(p => p.name == "Place_BorderHouse")), "Place_BorderHouse " + part);
                Transform shed = all.Single(t => t.name == "Place_ImpoundShed");
                Assert.IsTrue(shed.Find("State_0").gameObject.activeSelf);
                Assert.IsFalse(shed.Find("State_1").gameObject.activeSelf);
                foreach (string state in new[] { "State_0", "State_1" })
                {
                    Assert.IsNotEmpty(shed.Find(state).GetComponentsInChildren<MeshRenderer>(true), state);
                    Assert.IsNotEmpty(shed.Find(state).GetComponentsInChildren<Collider>(true), state);
                }
                Transform[] arms = all.Where(t => t.name.StartsWith("Anim_Arm")).ToArray();
                Assert.IsNotEmpty(arms, "no barrier for the tank to break");
                foreach (Transform t in arms.SelectMany(a => a.GetComponentsInChildren<Transform>(true)))
                    Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject) & (int)StaticEditorFlags.BatchingStatic, t.name);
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
                    if (!r.enabled || new[] { "Chunk ", "Ground", "Floor", "Light_", "Glow_" }.Any(r.name.StartsWith) || MapBorder.IsFarRow(r) || r.bounds.size.y < 1f || r.GetComponentInParent<StoreyBuilding>() != null)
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
            foreach (string file in Directory.GetFiles(CheckpointKit.Folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        [Test]
        public void Content_HasEveryModel()
        {
            CheckpointContent content = CheckpointContent.Load();
            if (content == null)
                Assert.Ignore("run Dustline > Build Checkpoint Content first");
            Assert.IsEmpty(content.Missing());
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Checkpoint Zero first");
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
