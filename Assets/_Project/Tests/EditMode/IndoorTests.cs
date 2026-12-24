using System;
using System.Collections.Generic;
using System.Linq;
using Dustline.Characters;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    // The people in the houses (Raid/Indoors) and what somebody off duty notices (Enemies/EnemyRest).
    public class IndoorTests
    {
        static readonly int[] none = new int[5];

        [Test]
        public void EveryScene_Comes_AndSquadsOnlyInBigHousesFromMediumOn()
        {
            foreach (RaidDifficulty difficulty in Enum.GetValues(typeof(RaidDifficulty)))
                foreach (bool easy in new[] { false, true })
                {
                    if (easy && difficulty != RaidDifficulty.Easy)
                        continue;
                    var random = new System.Random(5);
                    var seen = new HashSet<HouseScene>();
                    for (int i = 0; i < 400; i++)
                    {
                        HouseScene small = IndoorPlan.Pick(50f, 5, easy, difficulty, none, random), big = IndoorPlan.Pick(120f, 5, easy, difficulty, none, random);
                        Assert.AreNotEqual(HouseScene.Squad, small);
                        Assert.AreEqual(1, IndoorPlan.Men(IndoorPlan.Pick(120f, 1, easy, difficulty, none, random)));
                        seen.Add(big);
                    }
                    Assert.AreEqual(difficulty >= RaidDifficulty.Medium, seen.Contains(HouseScene.Squad), difficulty.ToString());
                    Assert.IsTrue(seen.Contains(HouseScene.Looter) && seen.Contains(HouseScene.Sleeper) && seen.Contains(HouseScene.Cards));
                    Assert.AreEqual(!easy, seen.Contains(HouseScene.Window));
                }
        }

        [Test]
        public void Who_FitsTheScene_AndBeginnersMeetScavengers()
        {
            var random = new System.Random(9);
            foreach (RaidDifficulty difficulty in Enum.GetValues(typeof(RaidDifficulty)))
                foreach (HouseScene scene in Enum.GetValues(typeof(HouseScene)))
                    for (int i = 0; i < 40; i++)
                    {
                        DifficultyRules.Row rules = DifficultyRules.Of(difficulty);
                        Assert.AreEqual(IndoorPlan.Men(scene), IndoorPlan.Who(scene, false, rules, random).Count);
                        if (scene != HouseScene.Squad)
                            Assert.IsTrue(IndoorPlan.Who(scene, true, rules, random).All(k => k == EnemyRoster.Scavenger));
                    }
        }

        [Test]
        public void TheNumber_CountsWhoIsThereAlready_AndLeavesRoom()
        {
            DifficultyRules.Row medium = DifficultyRules.Of(RaidDifficulty.Medium);
            Assert.AreEqual(medium.Indoors, IndoorPlan.More(medium, 0, 20));
            Assert.AreEqual(medium.Indoors - 3, IndoorPlan.More(medium, 3, 20));
            Assert.AreEqual(IndoorPlan.FewestMore, IndoorPlan.More(medium, 30, 20));
            Assert.AreEqual(1, IndoorPlan.More(medium, 0, 1));
            Assert.AreEqual(0, IndoorPlan.More(medium, 0, -3));
        }

        // Whoever opens a door gets a moment: at least as long as a windup on top, longer the less they expect him.
        [Test]
        public void WhoeverIsBusy_NeedsAMoment_AndSeesLess()
        {
            foreach (RestPose pose in Enum.GetValues(typeof(RestPose)))
            {
                Assert.GreaterOrEqual(RestRules.Startle(pose), 0.7f, pose.ToString());
                Assert.LessOrEqual(RestRules.Startle(pose), RestRules.Startle(RestPose.Sleep));
                Assert.Less(RestRules.GetUp(pose), RestRules.Startle(pose), pose + ": on his feet before he shoots");
                Assert.LessOrEqual(RestRules.Sight(pose), 1f);
            }
            Assert.AreEqual(0f, RestRules.Sight(RestPose.Sleep));
        }

        [Test]
        public void Poses_KnowTheBonesOfTheModel()
        {
            string[] bones =
            {
                "Pelvis", "Spine", "Chest", "Neck", "Head", "ArmL", "ArmR", "ElbowL", "ElbowR", "HandL", "HandR", "LegL", "LegR", "KneeL", "KneeR", "FootL", "FootR", "ToeL", "ToeR"
            };
            foreach (RestPose pose in Enum.GetValues(typeof(RestPose)))
                CollectionAssert.IsSubsetOf(RestPoser.Bones(pose).Distinct(), bones);
            Assert.IsFalse(RestPoser.HasPose(RestPose.Stand));
            Assert.IsFalse(RestPoser.HasPose(RestPose.Search));
        }

        // legs to the front, whatever way he looks
        [Test]
        public void Sitting_TheKneesAreInFront()
        {
            var root = new GameObject("Visual");
            try
            {
                Transform Bone(string name, Transform parent, Vector3 at)
                {
                    Transform t = new GameObject(name).transform;
                    t.SetParent(parent, false);
                    t.position = at;
                    return t;
                }
                Transform pelvis = Bone("Pelvis", root.transform, new Vector3(0f, 0.57f, 0f));
                Transform leg = Bone("LegL", pelvis, new Vector3(-0.1f, 0.55f, 0f));
                Transform knee = Bone("KneeL", leg, new Vector3(-0.1f, 0.29f, 0f));
                Transform foot = Bone("FootL", knee, new Vector3(-0.1f, 0.08f, 0f));
                root.transform.rotation = Quaternion.Euler(0f, 130f, 0f);
                new RestPoser(root.transform, RestPose.Sit, 0f).Apply(1f, 0f);
                Vector3 Local(Transform t) => root.transform.InverseTransformPoint(t.position);
                Assert.Greater(Local(knee).z, 0.12f, "knee");
                Assert.Greater(Local(foot).z, 0.1f, "foot");
                Assert.Less(Local(foot).y, Local(knee).y - 0.1f, "the foot hangs down");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static readonly string[] MapIds = RaidMaps.All.Where(m => m.Available).Select(m => m.Id).ToArray();

        // In the scene and on the NavMesh as they were built last: from every start there are enough houses with room in them.
        [Test]
        public void EveryMap_HasHousesWithRoom([ValueSource(nameof(MapIds))] string id)
        {
            RaidMap map = RaidMaps.Get(id);
            string mesh = AssetDatabase.FindAssets("t:NavMeshData").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => System.IO.Path.GetFileNameWithoutExtension(p) == map.Scene + "_NavMesh");
            Assert.IsNotNull(mesh, map.Scene);
            NavMesh.RemoveAllNavMeshData();
            NavMeshDataInstance ground = NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(mesh));
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/_Project/Scenes/{map.Scene}.unity");
            try
            {
                var houses = new List<Houses.House>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (BuildingCutaway c in root.GetComponentsInChildren<BuildingCutaway>(true))
                        houses.Add(new Houses.House { Centre = c.Center, Yaw = c.Yaw, Size = c.Size, Floors = 1 });
                    foreach (Dustline.World.StoreyBuilding b in root.GetComponentsInChildren<Dustline.World.StoreyBuilding>(true))
                        if (!b.IsOpenStructure)
                            houses.Add(new Houses.House { Centre = new Vector3(b.Footprint.center.x, 0f, b.Footprint.center.y), Size = b.Footprint.size, Floors = b.Storeys });
                }
                var random = new System.Random(2);
                Houses.House[] open = houses.Where(h => Houses.Spots(h, Houses.Openings(h), random).Count >= 3 && Houses.Openings(h).Count > 0).ToArray();
                foreach (Vector2 start in map.Spawns)
                {
                    int far = open.Count(h => Vector2.Distance(new Vector2(h.Centre.x, h.Centre.z), start) >= (id == "valeria" ? IndoorPlan.EasyFromStart : IndoorPlan.FromStart));
                    Assert.GreaterOrEqual(far, 2, $"{id} from {start}: {open.Length} of {houses.Count} houses have room");
                }
                foreach (FortPlan.Site site in FortPlan.Sites(id))
                {
                    Houses.House house = houses.Find(h => h.Contains(new Vector3(site.At.x, 0f, site.At.y)));
                    Assert.IsNotNull(house, $"{id}: no building at the stronghold {site.Id}");
                    Assert.GreaterOrEqual(Houses.Openings(house).Count, 1, $"{id} {site.Id}: a way in");
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
                ground.Remove();
            }
        }
    }
}
