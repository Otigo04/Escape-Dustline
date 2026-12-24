using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    // The scene after "Dustline/Build Tutorial": bushes along the walls, no rock to walk through.
    public class TutorialSurroundingsTests
    {
        [Test]
        public void Tutorial_HasAnEdgeToSeeAndSolidRocks()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Raid_Tutorial.unity");
            GameObject[] roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            GameObject around = roots.FirstOrDefault(g => g.name == "Tutorial Surroundings");
            Assert.IsNotNull(around, "run Dustline/Build Tutorial");
            Assert.Greater(around.GetComponentsInChildren<MeshRenderer>().Length, 3, "the bushes along the walls");
            Physics.SyncTransforms();
            foreach (MeshRenderer rock in roots.First(g => g.name == "Raid Environment").GetComponentsInChildren<MeshRenderer>().Where(r => r.name.StartsWith("Raid_Rock")))
            {
                Bounds b = rock.bounds;
                if (b.max.y < 0.24f || Mathf.Max(Mathf.Abs(b.center.x), Mathf.Abs(b.center.z)) > MapBorders.TutorialHalf)
                    continue;
                Assert.IsTrue(Physics.CheckSphere(new Vector3(b.center.x, b.max.y * 0.5f, b.center.z), 0.1f), rock.name + " can be walked through");
            }
        }
    }
}
