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
    // The built scene of Blackpine Forest (Dustline > Build Blackpine Forest). Skipped as long as it was never built.
    public class ForestSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Forest.unity";
        const string Level = "Forest Level";

        [Test]
        public void Scene_IsInTheBuildSettings()
        {
            NeedsScene();
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
        }

        [Test]
        public void EverythingIsReachable() => InScene(() => Assert.IsEmpty(ForestNavCheck.Run()));

        [Test]
        public void Containers_Squads_And_Exits_AreAsInTheLayout()
        {
            InScene(() =>
            {
                Assert.AreEqual(ForestLayout.Containers.Length, All<LootContainer>().Length, "containers");
                Assert.AreEqual(ForestLayout.Squads.Length, All<SquadBrain>().Length, "squads");
                Assert.AreEqual(ForestLayout.Squads.Sum(s => s.Members.Sum(m => m.Count)), All<RangedEnemy>().Length, "enemies");
                CollectionAssert.AreEquivalent(ForestLayout.Exits.Select(e => e.Name), All<ExtractionZone>().Select(e => e.DisplayName));
                Assert.AreEqual(1, All<RaidVariants>().Length, "rolls the variants and the start");
                Assert.AreEqual(1, All<ForestAmbience>().Length);
                Vector3 player = GameObject.Find("Player (Placeholder)").transform.position;
                Assert.Less(Vector2.Distance(new Vector2(player.x, player.z), ForestLayout.PlayerStarts[0]), 0.1f);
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
                    float low = container.GetComponentsInChildren<Renderer>().Min(r => r.bounds.min.y) - ForestLayout.HeightAt(at.x, at.z) - ForestLayout.Containers.First(c => Vector2.Distance(c.At, new Vector2(at.x, at.z)) < 0.6f).Lift;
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
                    float floor = ForestLayout.HeightAt(at.x, at.z);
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
                foreach (ForestLayout.Structure s in ForestLayout.Structures)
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

        // ForestDirector finds these by name; what it moves must be neither static nor in the NavMesh
        [Test]
        public void WhatTheGameSwitchesAndTurns_IsThere()
        {
            InScene(() =>
            {
                Transform[] all = GameObject.Find(Level).GetComponentsInChildren<Transform>(true);
                foreach (string part in new[] { "Anim_Turn", "Anim_Wheel", "Anim_Saw", "Light_Chain_0", "Light_Chain_1", "Light_Chain_2", "Light_Chain_3", "Light_Star", "Light_Ring", "Light_Lamps", "Light_Window_0" })
                    Assert.IsTrue(all.Any(t => t.name == part), part);
                foreach (Transform t in all.Where(t => t.name.StartsWith("Anim_")))
                    foreach (Transform part in t.GetComponentsInChildren<Transform>(true))
                        Assert.AreEqual(0, (int)GameObjectUtility.GetStaticEditorFlags(part.gameObject), $"{t.parent.name} {part.name}");
            });
        }

        // a few meshes for all trees, one material that may be drawn as copies, and only cells the ForestTrees know
        [Test]
        public void TheCrowns_ShareTheirMeshes()
        {
            InScene(() =>
            {
                Transform wood = GameObject.Find(Level).transform.Find("Wood Crowns");
                Assert.IsNotNull(wood.GetComponent<ForestTrees>());
                MeshRenderer[] crowns = wood.GetComponentsInChildren<MeshRenderer>(true);
                Assert.AreEqual(ForestDressing.Generate().Count(s => ForestKit.IsTree(s.Piece)), crowns.Length);
                Assert.LessOrEqual(crowns.Select(c => c.GetComponent<MeshFilter>().sharedMesh).Distinct().Count(), ForestKit.Trees.Length);
                Material material = crowns.Select(c => c.sharedMaterial).Distinct().Single();
                Assert.IsTrue(material.enableInstancing);
                foreach (MeshRenderer c in crowns)
                    Assert.IsNotNull(c.GetComponent<CameraRig.FadeGroup>());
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
            foreach (string file in Directory.GetFiles(ForestKit.Folder, "*", SearchOption.AllDirectories))
                Assert.Less(new FileInfo(file).Length, 60L * 1024 * 1024, file);
        }

        [Test]
        public void Content_HasEveryModel()
        {
            ForestContent content = ForestContent.Load();
            if (content == null)
                Assert.Ignore("run Dustline > Build Forest Content first");
            Assert.IsEmpty(content.Missing());
            // LakeIce joins the states while the game runs
            foreach (string floe in new[] { ForestContent.IceFloeA, ForestContent.IceFloeB, ForestContent.IceFloeC, ForestContent.IceFloeSafe })
                foreach (MeshFilter filter in content.Get(floe).GetComponentsInChildren<MeshFilter>(true))
                {
                    Assert.IsTrue(filter.sharedMesh.isReadable, floe + " " + filter.name);
                    // packed normals cannot be combined, the lake would stay empty
                    Mesh one = LakeIce.Unpacked(filter.sharedMesh), all = new Mesh();
                    all.CombineMeshes(new[] { new CombineInstance { mesh = one, transform = filter.transform.localToWorldMatrix } }, true, true);
                    Assert.AreEqual(filter.sharedMesh.vertexCount, all.vertexCount, floe + " " + filter.name);
                    Assert.Less(all.bounds.size.y, 0.3f, floe + " lies flat");
                    Object.DestroyImmediate(one);
                    Object.DestroyImmediate(all);
                }
            // the game turns the models and their moving parts itself
            foreach (GameObject prefab in content.prefabs)
                foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
                    if (t == prefab.transform || t.name.StartsWith("Anim_"))
                        Assert.Less(Quaternion.Angle(Quaternion.identity, t.localRotation), 0.1f, prefab.name + " " + t.name);
            foreach (string state in new[] { "State_0", "State_1", "State_2", "State_3" })
                Assert.IsNotNull(content.Get(ForestContent.IceFloeA).transform.Find(state), state);
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include);

        static void NeedsScene()
        {
            if (!File.Exists(ScenePath))
                Assert.Ignore("run Dustline > Build Blackpine Forest first");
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
