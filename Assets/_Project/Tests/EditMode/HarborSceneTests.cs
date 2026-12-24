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
using Layout = Dustline.Raid.HarborLayout;

namespace Dustline.Tests
{
    // The built scene of Rust Harbor (Dustline > Build Rust Harbor). Skipped as long as it was never built.
    public class HarborSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Harbor.unity";
        const string Level = "Harbor Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(HarborNavCheck.Run()));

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
                Assert.AreEqual(1, All<HarborAmbience>().Length);
                Assert.AreEqual(1, All<FloorTracker>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(Layout.Flat(player), Layout.PlayerStarts[0]), 0.1f);
            });
        }

        [Test]
        public void EveryBuilding_HasItsStoreys()
        {
            InScene(() =>
            {
                StoreyBuilding[] all = All<StoreyBuilding>();
                foreach (Layout.Building b in Layout.Buildings)
                {
                    StoreyBuilding part = all.SingleOrDefault(o => o.name == b.Name);
                    Assert.IsNotNull(part, b.Name);
                    // a bridge has nothing below it
                    for (int i = b.Open ? 1 : 0; i < b.Storeys; i++)
                        Assert.IsNotEmpty(part.transform.Find("L" + i).GetComponentsInChildren<Renderer>(true), $"{b.Name} L{i}");
                }
            });
        }

        // ring, landings, guns, boardwalks and bridges carry at the height of the plan
        [Test]
        public void FeetFindAFloor()
        {
            InScene(() =>
            {
                Physics.SyncTransforms();
                var spots = new List<Vector3> { HarborPlan.BossHome, Layout.LinerGangway };
                spots.AddRange(HarborPlan.Harpoons.Concat(HarborPlan.WaterCannons).Select(g => g.at));
                spots.AddRange(HarborPlan.Landings.Select(l => l.Land));
                spots.AddRange(Layout.Snipers.Select(s => s.Position));
                spots.AddRange(Layout.BoxBridges.Select(b => b.Position));
                spots.AddRange(Layout.QuayRing.Select(p => Layout.At(p.x, p.y)));
                spots.AddRange(Layout.Boardwalks.Select(w => Layout.At(w.Area.center.x, w.Area.center.y)));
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
            foreach (string file in Directory.GetFiles(HarborKit.Folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        [Test]
        public void Content_HasEveryModel()
        {
            HarborContent content = HarborContent.Load();
            if (content == null)
                Assert.Ignore("run Dustline > Build Harbor Content first");
            Assert.IsEmpty(content.Missing());
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Rust Harbor first");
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
