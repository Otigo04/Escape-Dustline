using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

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
            if (!File.Exists(ScenePath))
                Assert.Fail("Raid_Suburbs.unity is missing, run Dustline > Build Suburbs (Greybox)");
            // opening the map would throw away unsaved work in the open scene
            if (EditorSceneManager.GetActiveScene().isDirty)
                Assert.Inconclusive("save the open scene first");

            string previous = EditorSceneManager.GetActiveScene().path;
            try
            {
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                Assert.AreEqual("", SuburbsNavCheck.Run());
            }
            finally
            {
                if (!string.IsNullOrEmpty(previous))
                    EditorSceneManager.OpenScene(previous, OpenSceneMode.Single);
            }
        }
    }
}
