using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    public class SuburbsSceneTests
    {
        const string ScenePath = "Assets/_Project/Scenes/Raid_Suburbs.unity";

        [Test]
        public void Greybox_SceneIsInTheBuildSettings()
        {
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && s.path == ScenePath),
                "run Dustline > Build Suburbs (Greybox), it adds the scene to the build settings");
        }

        [Test]
        public void Greybox_EverythingIsReachableFromTheStart()
        {
            InScene(() => Assert.AreEqual("", SuburbsNavCheck.Run()));
        }

        // walking time from the start at the player's 4 m/s, along the NavMesh
        [TestCase("bus", 25f, 40f)]
        [TestCase("drain", 45f, 70f)]
        [TestCase("rail", 55f, 85f)]
        public void Greybox_ExitsAreInTheirTimeWindows(string exit, float minSeconds, float maxSeconds)
        {
            InScene(() =>
            {
                Vector3 goal = SuburbsLayout.Extractions.First(e => e.Id == exit).Position;
                NavMesh.SamplePosition(SuburbsLayout.PlayerStart, out NavMeshHit a, 3f, NavMesh.AllAreas);
                NavMesh.SamplePosition(goal, out NavMeshHit b, 3f, NavMesh.AllAreas);
                var path = new NavMeshPath();
                Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path), "no path to " + exit);

                float length = 0f;
                for (int i = 1; i < path.corners.Length; i++)
                    length += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                Assert.That(length / 4f, Is.InRange(minSeconds, maxSeconds), $"{exit}: {length:F0} m");
            });
        }

        static void InScene(System.Action check)
        {
            if (!File.Exists(ScenePath))
                Assert.Fail("Raid_Suburbs.unity is missing, run Dustline > Build Suburbs (Greybox)");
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
