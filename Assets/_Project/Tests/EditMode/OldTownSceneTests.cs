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
using Layout = Dustline.Raid.OldTownLayout;

namespace Dustline.Tests
{
    // The built scene of Old Tungelheim (Dustline > Build Old Tungelheim). Skipped as long as it was never built.
    public class OldTownSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_OldTown.unity";
        const string Level = "Old Town Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(OldTownNavCheck.Run()));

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
                Assert.AreEqual(1, All<OldTownAmbience>().Length);
                Assert.AreEqual(1, All<FloorTracker>().Length);
                Assert.AreEqual(OldTownPlan.Columns.Length, All<HallColumn>().Length);
                Assert.AreEqual(1, All<HallBell>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(Layout.Flat(player), Layout.PlayerStarts[0]), 0.1f);
            });
        }

        [Test]
        public void EveryHouse_HasThreeStoreys()
        {
            InScene(() =>
            {
                StoreyBuilding[] all = All<StoreyBuilding>();
                foreach (OldTownPlan.House h in OldTownPlan.Houses)
                {
                    StoreyBuilding house = all.SingleOrDefault(b => b.name == "House " + h.Id);
                    Assert.IsNotNull(house, h.Id);
                    foreach (string level in new[] { "L0", "L1", "L2" })
                        Assert.IsNotEmpty(house.transform.Find(level).GetComponentsInChildren<Renderer>(true), $"{h.Id} {level}");
                    Assert.IsNotNull(house.GetComponent<OldTownInteriors>(), h.Id);
                }
            });
        }

        // roofs, bridges, both sides of the stairs and the tunnel carry at the height of the plan
        [Test]
        public void FeetFindAFloor()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var spots = new List<Vector3>();
                foreach (OldTownPlan.Link link in OldTownPlan.Links)
                {
                    spots.Add(link.From);
                    spots.Add(link.To);
                    if (link.Kind == OldTownPlan.LinkKind.Bridge)
                        spots.Add((link.From + link.To) * 0.5f);
                }
                foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
                {
                    spots.Add(stair.Town);
                    spots.Add(stair.Below);
                }
                spots.AddRange(OldTownPlan.HourDoors);
                var bad = new List<string>();
                foreach (Vector3 p in spots)
                    if (!Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - p.y) > 0.12f)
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

        // what clock, events and trams find by name and switch or turn is neither static nor merged
        [Test]
        public void WhatTheGameSwitchesAndTurns_IsThere()
        {
            InScene(() =>
            {
                Transform[] all = GameObject.Find(Level).GetComponentsInChildren<Transform>(true);
                foreach (string part in new[] { "Light_Window", "Light_Lamp", "Anim_HandMinute", "Anim_HandHour", "Anim_Curtain" })
                {
                    Transform[] found = all.Where(t => t.name.StartsWith(part)).ToArray();
                    Assert.IsNotEmpty(found, part);
                    foreach (Transform t in found.SelectMany(f => f.GetComponentsInChildren<Transform>(true)))
                        Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(t.gameObject) & (int)StaticEditorFlags.BatchingStatic, $"{t.parent.name} {t.name}");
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
            foreach (string file in Directory.GetFiles(OldTownKit.Folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        [Test]
        public void Content_HasEveryModel()
        {
            OldTownContent content = OldTownContent.Load();
            if (content == null)
                Assert.Ignore("run Dustline > Build Old Town Content first");
            Assert.IsEmpty(content.Missing());
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Old Tungelheim first");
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
