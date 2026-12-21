using System.IO;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Dustline.Tests
{
    public class MapFloorTests
    {
        [Test]
        public void TheSlabAndWhatLiesOnIt_MoveDownToTheFloorTop()
        {
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Floor", 0f, 0.1f), 1e-5f);
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Floor.001", -0.001f, 0.099f), 1e-5f);
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Deco_Rug", 0.09f, 0.11f), 1e-5f, "a rug on the slab");
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Hay", 0.09f, 1.2f), 1e-5f, "hay on the slab");
            Assert.AreEqual(0f, MapFloor.DropFor("Floor", 0f, 0.3f), "the pavilion's deck stays");
            Assert.AreEqual(0f, MapFloor.DropFor("Wardrobe", 0f, 2f), "furniture stands on the ground already");
            Assert.AreEqual(0f, MapFloor.DropFor("Deco_Fire", 0.14f, 0.5f), "in the fireplace, not on the floor");
            Assert.AreEqual(0f, MapFloor.DropFor("Wall_Back", -0.01f, 3f));
        }

        [Test]
        public void FloorTop_LiesJustAboveTheGround()
        {
            Assert.That(MapFloor.Top, Is.InRange(0.005f, 0.03f));
            Assert.AreEqual(MapFloor.Top, MapFloor.StandHeight(true));
            Assert.AreEqual(0f, MapFloor.StandHeight(false));
        }

        [TestCase("Assets/_Project/Scenes/Raid.unity")]
        [TestCase("Assets/_Project/Scenes/Raid_Suburbs.unity")]
        public void InTheBuiltMaps_FloorsAreLowered_AndNoContainerSinks(string path)
        {
            InScene(path, () =>
            {
                Renderer[] insides = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Where(r => r.name == "Inside").ToArray();
                Assert.That(insides.Length, Is.GreaterThan(5), "buildings with an inside");
                foreach (Renderer inside in insides)
                {
                    // no floor face is left at the old height
                    Mesh mesh = inside.GetComponent<MeshFilter>().sharedMesh;
                    Matrix4x4 world = inside.transform.localToWorldMatrix;
                    Vector3[] v = mesh.vertices, n = mesh.normals;
                    int high = 0;
                    for (int i = 0; i < v.Length; i++)
                    {
                        Vector3 p = world.MultiplyPoint3x4(v[i]);
                        if (n[i].y > 0.9f && Mathf.Abs(p.y - MapFloor.ModelFloorTop) < 0.004f)
                            high++;
                    }
                    Assert.That(high, Is.LessThan(4), inside.transform.parent.name + " still has a floor at 0.10");
                }

                foreach (var container in Object.FindObjectsByType<Loot.LootContainer>(FindObjectsInactive.Include))
                {
                    float bottom = container.GetComponentsInChildren<Renderer>(true).Min(r => r.bounds.min.y);
                    Assert.That(bottom, Is.GreaterThan(MapFloor.Top - 0.03f), container.name + " sinks");
                }
            });
        }

        internal static void InScene(string path, System.Action check)
        {
            if (!File.Exists(path))
                Assert.Fail(path + " is missing");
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
