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

        [Test]
        public void Kit_EveryModelExists()
        {
            foreach (string model in SuburbsKit.AllModels())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(model)), model);
        }

        [Test]
        public void Greybox_DressingIsMerged_OneMeshPerChunkAndMaterial()
        {
            InScene(() =>
            {
                GameObject chunks = GameObject.Find("Suburbs Chunks");
                Assert.IsNotNull(chunks, "no merged chunks in the scene");
                var seen = new System.Collections.Generic.HashSet<string>();
                foreach (MeshRenderer r in chunks.GetComponentsInChildren<MeshRenderer>())
                {
                    Assert.AreEqual(1, r.sharedMaterials.Length, r.name);
                    string[] parts = r.name.Split(' ');
                    Assert.IsTrue(seen.Add($"{parts[1]} {parts[2]} {r.sharedMaterial.name} {r.shadowCastingMode}"), "twice: " + r.name);
                }

                Assert.Greater(seen.Count, 20);
                GameObject dressing = GameObject.Find("Suburbs Dressing");
                // only tall pieces and moving cloth keep their own renderers
                foreach (Transform piece in dressing.transform)
                {
                    MeshRenderer[] own = piece.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && !Moves(r.transform)).ToArray();
                    if (own.Length > 0)
                        Assert.Greater(own.Max(r => r.bounds.max.y), 2f, piece.name + " is low but was not merged");
                }
            });
        }

        [Test]
        public void Greybox_EveryHouse_HasItsRoofAndWallSides_AsFewRenderers()
        {
            InScene(() =>
            {
                foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                {
                    GameObject house = GameObject.Find("Buildings/" + plot.Id);
                    Assert.IsNotNull(house, plot.Id);
                    string[] names = house.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled).Select(r => r.name).ToArray();
                    // a ruin (Build 5) lost its roof
                    foreach (string part in new[] { "Deco_Roof", "Wall_Front", "Wall_Back", "Wall_Left", "Wall_Right" })
                        if (part != "Deco_Roof" || !plot.Ruin)
                            CollectionAssert.Contains(names, part, plot.Id);
                    // each door leaf swings on its own (SwingDoor), what stands about in there is one more (DressingGuard.Indoors)
                    Assert.LessOrEqual(names.Count(n => !n.StartsWith("Deco_DoorLeaf") && !n.StartsWith("Chunk Inside")), 6, plot.Id + ": " + string.Join(", ", names));
                }
            });
        }

        [Test]
        public void Greybox_EveryEnterableBuilding_HasACutaway_WithRoofAndFourWalls()
        {
            InScene(() =>
            {
                var ids = SuburbsLayout.Plots.Select(p => p.Id).Concat(SuburbsLayout.Buildings.Where(b => b.Enterable).Select(b => b.Id));
                foreach (string id in ids)
                {
                    GameObject building = GameObject.Find("Buildings/" + id);
                    Assert.IsNotNull(building, id);
                    var cutaway = building.GetComponent<BuildingCutaway>();
                    Assert.IsNotNull(cutaway, id + " has no cutaway");
                    if (!SuburbsLayout.Plots.Any(p => p.Id == id && p.Ruin))
                        Assert.IsNotNull(cutaway.Roof, id + " roof");
                    foreach (WallSide side in System.Enum.GetValues(typeof(WallSide)))
                        Assert.IsNotNull(cutaway.Wall(side), $"{id} {side}");
                }
            });
        }

        // The cutaway hides the roof and ghosts the near walls; the room stays solid. So the room must open when the player
        // stands in the middle, the roof must cover that spot, and nothing in the room may reach above head height
        // (the church tower once sat in the room group and hid the player).
        [Test]
        public void Greybox_EveryCutaway_OpensInTheMiddle_AndItsRoomStaysLow()
        {
            InScene(() =>
            {
                var cutaways = GameObject.Find("Buildings").GetComponentsInChildren<BuildingCutaway>();
                int expected = SuburbsLayout.Plots.Length + SuburbsLayout.Buildings.Count(b => b.Enterable);
                Assert.AreEqual(expected, cutaways.Length);
                foreach (BuildingCutaway cutaway in cutaways)
                {
                    string id = cutaway.name;
                    Assert.IsNotNull(cutaway.Room, id + " room");
                    Bounds room = cutaway.Room.bounds;
                    Vector3 middle = new Vector3(room.center.x, 0f, room.center.z);
                    Assert.IsTrue(cutaway.Contains(middle), id + ": the middle of the room does not open the building");
                    if (cutaway.Roof != null)
                    {
                        Bounds roof = cutaway.Roof.bounds;
                        Assert.IsTrue(middle.x > roof.min.x && middle.x < roof.max.x && middle.z > roof.min.z && middle.z < roof.max.z,
                            id + ": the roof does not cover the room");
                    }
                    Assert.LessOrEqual(room.max.y, CutawayMath.RoomMaxHeight + 0.01f,
                        id + ": something in the room reaches above head height and would hide the player");
                }
            });
        }

        [Test]
        public void Greybox_Containers_CarryTheLootTierOfTheirZone()
        {
            InScene(() =>
            {
                var containers = GameObject.Find("Containers").GetComponentsInChildren<Dustline.Loot.LootContainer>();
                Assert.AreEqual(SuburbsLayout.Containers.Length, containers.Length);
                foreach (SuburbsLayout.ContainerSpot spot in SuburbsLayout.Containers)
                {
                    var c = containers.OrderBy(x => (x.transform.position - new Vector3(spot.X, 0f, spot.Z)).sqrMagnitude).First();
                    // the small containers never roll the zone's table (Build 5)
                    int tier = RaidVariety.BonusTier(spot.Model, SuburbsLayout.LootTier(spot.Zone));
                    Dustline.Loot.LootBonus bonus = c.Bonus;
                    if (tier == 0)
                        Assert.IsFalse(bonus.Active, $"{spot.Model} at {spot.X},{spot.Z}");
                    else
                        Assert.AreEqual("Loot_Tier" + tier, bonus.Table.name, $"{spot.Model} at {spot.X},{spot.Z}");
                }
            });
        }

        // parts under an Anim_ pivot (seats, cloth, the seesaw board) keep their own renderers
        static bool Moves(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Anim_"))
                    return true;
            return false;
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
