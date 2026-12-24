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
        public void FurnitureOfTheFloorPlans_MovesAsAWhole()
        {
            // foot, a board as thin as a rug at the height of the floor slab, a lid: all go up by the same 2 cm
            foreach (float bottom in new[] { 0f, 0.1f, 0.12f, 0.8f })
                Assert.AreEqual(-MapFloor.Top, MapFloor.DropFor("Room_Shelf", bottom, bottom + 0.04f), 1e-5f);
        }

        [Test]
        public void TheSlabAndWhatLiesOnIt_MoveDownToTheFloorTop()
        {
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Floor", 0f, 0.1f), 1e-5f);
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Floor.001", -0.001f, 0.099f), 1e-5f);
            Assert.AreEqual(MapFloor.Drop, MapFloor.DropFor("Deco_Rug", 0.09f, 0.11f), 1e-5f, "a rug on the slab");
            Assert.AreEqual(0.09f - MapFloor.Top, MapFloor.DropFor("Hay", 0.09f, 1.2f), 1e-5f, "hay on the slab");
            Assert.AreEqual(0f, MapFloor.DropFor("Floor", 0f, 0.3f), "the pavilion's deck stays");
            Assert.AreEqual(0f, MapFloor.DropFor("Wardrobe", 0f, 2f), "furniture stands on the ground already");
            Assert.AreEqual(0f, MapFloor.DropFor("Deco_Fire", 0.14f, 0.5f), "in the fireplace, not on the floor");
            Assert.AreEqual(0f, MapFloor.DropFor("Wall_Back", -0.01f, 3f));
        }

        [Test]
        public void Rugs_EndUpFlat_AndFurniture_StandsOnTheFloor()
        {
            Assert.AreEqual(MapFloor.Top + MapFloor.RugHeight, 0.125f - MapFloor.DropFor("Deco_Rug", 0.1f, 0.125f), 1e-5f, "a thick rug");
            Assert.AreEqual(MapFloor.Top, -0.01f + MapFloor.LiftFor(-0.01f), 1e-5f, "a table's foot");
            Assert.AreEqual(0f, MapFloor.LiftFor(MapFloor.Top));
            Assert.AreEqual(0f, MapFloor.LiftFor(0.8f), "a shelf on the wall");
        }

        [Test]
        public void FloorTop_LiesJustAboveTheGround()
        {
            Assert.That(MapFloor.Top, Is.InRange(0.005f, 0.03f));
            Assert.AreEqual(MapFloor.Top + MapFloor.RugHeight, MapFloor.StandHeight(true));
            Assert.AreEqual(0f, MapFloor.StandHeight(false));
        }

        // every piece of furniture of every house and landmark model stands on the lowered floor, rugs lie flat on it
        [Test]
        public void InEveryModel_FurnitureStandsOnTheFloor()
        {
            var problems = new System.Collections.Generic.List<string>();
            foreach (string model in SuburbsKit.AllModels().Where(m => !SuburbsKit.Props.ContainsKey(m) && !SuburbsKit.Animals.Contains(m)))
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(model));
                if (prefab == null)
                    continue;
                GameObject house = Object.Instantiate(prefab);
                try
                {
                    MeshRenderer slab = house.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => MapFloor.IsModelFloor(r.name, r.bounds.max.y));
                    if (slab == null)
                        continue;
                    Bounds room = slab.bounds;
                    BuildingFloors.Lower(house, new Vector3(room.center.x, 0f, room.center.z), 0f, new Vector2(room.size.x + 0.1f, room.size.z + 0.1f));
                    foreach (MeshRenderer r in house.GetComponentsInChildren<MeshRenderer>())
                    {
                        Bounds b = r.bounds;
                        bool inside = Mathf.Abs(b.center.x - room.center.x) < room.extents.x - 0.6f && Mathf.Abs(b.center.z - room.center.z) < room.extents.z - 0.6f;
                        if (!inside || r.name.StartsWith("COL_") || r.name.StartsWith("Floor") || r.name.StartsWith("Wall") || b.min.y > 0.06f)
                            continue;
                        // the parts of a piece of furniture move together: up to a centimetre in the floor is not seen
                        bool flat = b.max.y < MapFloor.Top + MapFloor.RugHeight + 0.002f;
                        if (flat ? b.max.y < MapFloor.Top + 0.004f : b.min.y < MapFloor.Top - 0.012f)
                            problems.Add($"{model}/{r.name} {b.min.y:0.000} to {b.max.y:0.000}");
                    }
                }
                finally
                {
                    Object.DestroyImmediate(house);
                }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [TestCase("Assets/_Project/Scenes/Raid.unity")]
        [TestCase("Assets/_Project/Scenes/Raid_Suburbs.unity")]
        public void InTheBuiltMaps_FloorsAreLowered_AndNoContainerSinks(string path)
        {
            InScene(path, () =>
            {
                Renderer[] insides = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).Where(r => r.name == "Inside").ToArray();
                Assert.That(insides.Length, Is.GreaterThan(5), "buildings with an inside");
                var noFloor = new System.Collections.Generic.List<string>();
                foreach (Renderer inside in insides)
                {
                    // By world normals: the merged parts sit under roots that carry the turn of the FBX.
                    Mesh mesh = inside.GetComponent<MeshFilter>().sharedMesh;
                    Matrix4x4 world = inside.transform.localToWorldMatrix;
                    Vector3[] v = mesh.vertices;
                    int[] t = mesh.triangles;
                    float floor = 0f, high = 0f;
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 p = world.MultiplyPoint3x4(v[t[i]]);
                        Vector3 cross = Vector3.Cross(world.MultiplyPoint3x4(v[t[i + 1]]) - p, world.MultiplyPoint3x4(v[t[i + 2]]) - p) * 0.5f;
                        float area = cross.magnitude;
                        if (area < 1e-6f || Mathf.Abs(cross.y) < area * 0.95f)
                            continue;
                        if (cross.y > 0f && Mathf.Abs(p.y - MapFloor.Top) < 0.004f)
                            floor += area;
                        if (cross.y > 0f && Mathf.Abs(p.y - MapFloor.ModelFloorTop) < 0.004f)
                            high += area;
                    }
                    string house = inside.transform.parent.name;
                    Assert.That(high, Is.LessThan(0.5f), house + " still has a floor at 0.10");
                    // the pavilion's deck and the shelters have no slab
                    if (floor < 5f)
                        noFloor.Add(house);
                }
                Assert.That(noFloor.Count, Is.LessThan(insides.Length / 5), "no floor found in: " + string.Join(", ", noFloor));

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
