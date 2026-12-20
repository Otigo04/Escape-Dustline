using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    public class ValeriaSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid.unity";
        const string TutorialPath = "Assets/_Project/Scenes/Raid_Tutorial.unity";

        [Test]
        public void BothScenesAreInTheBuildSettings()
        {
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath));
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == TutorialPath), "the tutorial raid loads Raid_Tutorial");
        }

        [Test]
        public void TutorialScene_KeepsTheGuidedRaid()
        {
            InScene(TutorialPath, () =>
            {
                var director = Object.FindAnyObjectByType<Dustline.UI.TutorialDirector>(FindObjectsInactive.Include);
                Assert.IsNotNull(director, "the Tutorial object with its TutorialDirector");
                Assert.AreEqual(1, Object.FindObjectsByType<ExtractionZone>(FindObjectsInactive.Include).Length, "one way out in the tutorial");
            });
        }

        // The tutorial is the original first map and must stay exactly as it was (owner): start, the single exit, the
        // seven enemies, sixteen crates, the Tutorial object, no raid clock. A rebuild of Valeria must never touch it.
        [Test]
        public void TutorialScene_IsTheUnchangedOriginalMap()
        {
            Assert.IsNull(RaidMaps.ForScene(Dustline.Core.SceneNames.RaidTutorial), "no raid clock in the tutorial");
            Assert.AreEqual(0, MapBosses.HomesFor(Dustline.Core.SceneNames.RaidTutorial).Count(), "no boss marker in the tutorial");
            InScene(TutorialPath, () =>
            {
                var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
                string[] names = roots.Select(g => g.name).ToArray();
                foreach (string name in new[] { "Ground (Placeholder)", "Player (Placeholder)", "Raid Bounds", "Enemies", "Tutorial", "Extraction Zone", "Containers" })
                    CollectionAssert.Contains(names, name);
                CollectionAssert.DoesNotContain(names, "Valeria Level");

                GameObject Root(string n) => roots.First(g => g.name == n);
                Assert.That(Vector3.Distance(Root("Player (Placeholder)").transform.position, new Vector3(-16f, 1.1f, -16f)), Is.LessThan(0.01f));
                Assert.That(Vector3.Distance(Root("Extraction Zone").transform.position, new Vector3(16f, 0f, 16f)), Is.LessThan(0.01f));
                Assert.AreEqual(7, Root("Enemies").transform.childCount, "enemies");
                Assert.AreEqual(16, Root("Containers").transform.childCount, "crates");
                Assert.AreEqual(4, Root("Raid Bounds").transform.Cast<Transform>().Count(t => t.name.StartsWith("Wall")));
                Assert.AreEqual(0, Object.FindObjectsByType<Dustline.Enemies.SquadBrain>(FindObjectsInactive.Include).Length, "no squads added");
                var exit = Root("Extraction Zone").GetComponent<ExtractionZone>();
                Assert.AreEqual(ExitRule.Always, exit.Rule);
            });
        }

        [Test]
        public void Valeria_EverythingIsReachableFromTheStart()
        {
            InScene(ScenePath, () => Assert.AreEqual("", ValeriaNavCheck.Run()));
        }

        [Test]
        public void Valeria_ExitsAreInTheirTimeWindows_WithTheirRules()
        {
            InScene(ScenePath, () =>
            {
                ExtractionZone[] zones = Object.FindObjectsByType<ExtractionZone>(FindObjectsInactive.Include);
                Assert.AreEqual(ValeriaLayout.Exits.Length, zones.Length);
                foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                {
                    float length = ValeriaNavCheck.PathLength(ValeriaLayout.PlayerStart, e.Position);
                    Assert.That(length, Is.GreaterThan(0f), "no path to " + e.Id);
                    Assert.That(length / 4f, Is.InRange(e.MinSeconds, e.MaxSeconds), $"{e.Id}: {length:F0} m");
                    ExtractionZone zone = zones.FirstOrDefault(z => z.DisplayName == e.Name);
                    Assert.IsNotNull(zone, e.Name);
                    Assert.AreEqual(e.Rule, zone.Rule, e.Name);
                }
            });
        }

        [Test]
        public void Valeria_NoTutorialLeftAndOneWarlord()
        {
            InScene(ScenePath, () =>
            {
                Assert.IsNull(Object.FindAnyObjectByType<Dustline.UI.TutorialDirector>(FindObjectsInactive.Include));
                int bosses = Object.FindObjectsByType<Dustline.Enemies.RangedEnemy>(FindObjectsInactive.Include)
                    .Count(e => e.Definition != null && e.Definition.Rank == Dustline.Enemies.EnemyRank.Boss);
                Assert.AreEqual(1, bosses);
                Assert.AreEqual(ValeriaLayout.Squads.Length, Object.FindObjectsByType<Dustline.Enemies.SquadBrain>(FindObjectsInactive.Include).Length);
            });
        }

        static void InScene(string path, System.Action check)
        {
            if (!File.Exists(path))
                Assert.Fail(path + " is missing, run Dustline > Build Valeria");
            if (EditorSceneManager.GetActiveScene().isDirty)
                Assert.Inconclusive("save the open scene first");

            string previous = EditorSceneManager.GetActiveScene().path;
            try
            {
                if (previous != path)
                    EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                check();
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous) && previous != path)
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }
    }
}
