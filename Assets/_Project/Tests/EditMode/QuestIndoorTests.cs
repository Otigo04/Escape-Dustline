using System.Collections.Generic;
using System.Linq;
using Dustline.Quests;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    // A quest place in a house counts in the house only, not from the street through its wall (QuestRaidDirector.HouseOf).
    public class QuestIndoorTests
    {
        [Test]
        public void APlaceInAHouse_DoesNotCountAtItsWallOutside()
        {
            var place = new QuestPlace { id = "p", x = 10f, z = 5f, r = 8f };
            var house = new Houses.House { Centre = new Vector3(10f, 0f, 5f), Size = new Vector2(8f, 6f), Floors = 1 };
            Vector3 At(float x, float z) => new Vector3(10f + x, 1.1f, 5f + z);

            Assert.IsTrue(QuestRaidDirector.Counts(place, house, At(0f, 0f), 0f), "in the middle");
            Assert.IsTrue(QuestRaidDirector.Counts(place, house, At(3.4f, 0f), 0f), "with the back to the wall inside");
            Assert.IsFalse(QuestRaidDirector.Counts(place, house, At(4.4f, 0f), 0f), "against the wall outside");
            Assert.IsFalse(QuestRaidDirector.Counts(place, house, At(0f, -3.4f), 0f), "against the other wall outside");
            Assert.IsTrue(QuestRaidDirector.Counts(place, null, At(4.4f, 0f), 0f), "no house: the whole place, as before");
            Assert.IsFalse(QuestRaidDirector.Counts(place, null, At(8.1f, 0f), 0f), "outside of the place");
        }

        // On the NavMesh and in the scenes as they were built last.
        [TestCase("valeria", "v_farmhouse", true)]
        [TestCase("valeria", "v_barn", true)]
        [TestCase("valeria", "v_chapel", true)]
        [TestCase("valeria", "v_truck", false)]
        [TestCase("quarry", "k_canteen", true)]
        public void ThePlace_KnowsItsHouse(string mapId, string id, bool indoors)
        {
            RaidMap map = RaidMaps.Get(mapId);
            var errors = new List<string>();
            QuestPack pack = QuestPack.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Quests/quests.places.json").text, errors);
            QuestPlace place = pack.places.First(p => p.id == id);
            string mesh = AssetDatabase.FindAssets("t:NavMeshData").Select(AssetDatabase.GUIDToAssetPath).First(p => System.IO.Path.GetFileNameWithoutExtension(p) == map.Scene + "_NavMesh");
            NavMesh.RemoveAllNavMeshData();
            NavMeshDataInstance ground = NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(mesh));
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Project/Scenes/{map.Scene}.unity");
            try
            {
                var houses = new List<Houses.House>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (BuildingCutaway c in root.GetComponentsInChildren<BuildingCutaway>(true))
                        houses.Add(new Houses.House { Centre = c.Center, Yaw = c.Yaw, Size = c.Size, Floors = 1, Root = c.transform });
                    foreach (StoreyBuilding b in root.GetComponentsInChildren<StoreyBuilding>(true))
                        if (!b.IsOpenStructure)
                            houses.Add(new Houses.House { Centre = new Vector3(b.Footprint.center.x, 0f, b.Footprint.center.y), Size = b.Footprint.size, Floors = b.Storeys, Root = b.transform });
                }
                Houses.House house = QuestRaidDirector.HouseOf(place, houses);
                Assert.AreEqual(indoors, house != null, id);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                ground.Remove();
            }
        }
    }
}
