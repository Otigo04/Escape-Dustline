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
        static readonly int[] none = new int[Enum.GetValues(typeof(HouseScene)).Length];
        const int Later = BeginnerValeria.LastFirstLevel + 1;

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
                        HouseScene small = IndoorPlan.Pick(40f, 5, easy, Later, difficulty, none, random), big = IndoorPlan.Pick(120f, 5, easy, Later, difficulty, none, random);
                        Assert.AreNotEqual(HouseScene.Squad, small);
                        Assert.AreNotEqual(HouseScene.Rivals, small);
                        Assert.AreEqual(1, IndoorPlan.Men(IndoorPlan.Pick(120f, 1, easy, Later, difficulty, none, random)));
                        seen.Add(big);
                    }
                    Assert.AreEqual(difficulty >= RaidDifficulty.Medium, seen.Contains(HouseScene.Squad), difficulty.ToString());
                    foreach (HouseScene scene in Enum.GetValues(typeof(HouseScene)))
                        if (scene != HouseScene.Squad)
                            Assert.IsTrue(seen.Contains(scene), $"{scene}, {difficulty}, easy {easy}");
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
                        if (scene != HouseScene.Squad && scene != HouseScene.Rivals)
                            Assert.IsTrue(IndoorPlan.Who(scene, true, rules, random).All(k => k == EnemyRoster.Scavenger));
                    }
        }

        // The first three levels: nobody at the window, nobody hiding, no fight, and mostly one man at a time.
        [Test]
        public void TheFirstLevels_AreQuiet()
        {
            var random = new System.Random(3);
            int alone = 0;
            for (int i = 0; i < 1000; i++)
            {
                HouseScene scene = IndoorPlan.Pick(120f, 5, true, 1, RaidDifficulty.Easy, none, random);
                CollectionAssert.DoesNotContain(new[] { HouseScene.Window, HouseScene.Hider, HouseScene.Rivals, HouseScene.Squad }, scene);
                alone += IndoorPlan.Men(scene) == 1 ? 1 : 0;
            }
            Assert.Greater(alone, 750);
        }

        [Test]
        public void OneRaid_ShowsManyScenes_AndOneFightAtMost()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var random = new System.Random(seed);
                var used = new int[none.Length];
                for (int i = 0; i < 12; i++)
                    used[(int)IndoorPlan.Pick(80f, 5, false, 10, RaidDifficulty.Hard, used, random)]++;
                Assert.LessOrEqual(used[(int)HouseScene.Rivals], 1);
                Assert.GreaterOrEqual(used.Count(n => n > 0), 4, "seed " + seed);
            }
        }

        // "in den gebaeuden, aktuell ist wirklich nichts los"
        [Test]
        public void EveryThirdHouseAtFirst_ThenNearlyEverySecond()
        {
            DifficultyRules.Row easy = DifficultyRules.Of(RaidDifficulty.Easy);
            Assert.AreEqual(8, IndoorPlan.Homes(easy, true, 1, 24));
            Assert.That(IndoorPlan.Homes(easy, true, Later, 24) / 24f, Is.InRange(0.4f, 0.55f));
            foreach (RaidDifficulty difficulty in Enum.GetValues(typeof(RaidDifficulty)))
                Assert.That(DifficultyRules.Of(difficulty).Homes, Is.InRange(0.4f, 0.55f), difficulty.ToString());
            // enough men for that, even in the first levels
            Assert.GreaterOrEqual(IndoorPlan.Most(easy, true, 1, 0), IndoorPlan.Homes(easy, true, 1, 24));
            Assert.GreaterOrEqual(IndoorPlan.Most(easy, true, Later, 0), IndoorPlan.Homes(easy, true, Later, 24));
            Assert.AreEqual(IndoorPlan.FewestMore, IndoorPlan.Most(easy, false, 20, 100));
        }

        // Only as many as before count for the enemies of a map, so the camps keep their room.
        [Test]
        public void TheNumber_CountsWhoIsThereAlready_AndLeavesRoom()
        {
            DifficultyRules.Row medium = DifficultyRules.Of(RaidDifficulty.Medium);
            Assert.AreEqual(medium.Indoors, IndoorPlan.Counted(medium, false, 0, 20));
            Assert.AreEqual(medium.Indoors - 3, IndoorPlan.Counted(medium, false, 3, 20));
            Assert.AreEqual(IndoorPlan.FewestMore, IndoorPlan.Counted(medium, false, 30, 20));
            Assert.AreEqual(1, IndoorPlan.Counted(medium, false, 0, 1));
            Assert.AreEqual(0, IndoorPlan.Counted(medium, false, 0, -3));
            Assert.AreEqual(IndoorPlan.EasyCounted, IndoorPlan.Counted(medium, true, 0, 20));
        }

        // A shot in one house does not empty the next one, and whoever hides hears nothing at all.
        [Test]
        public void AShot_IsNotHeardInTheNextHouse()
        {
            foreach (HouseScene scene in Enum.GetValues(typeof(HouseScene)))
                Assert.LessOrEqual(Dustline.Combat.NoiseBus.PlayerShot * IndoorPlan.Hearing(scene), Mathf.Min(IndoorPlan.Apart, IndoorPlan.EasyApart), scene.ToString());
            Assert.AreEqual(0f, IndoorPlan.Hearing(HouseScene.Hider));
        }

        // There are many of them, so they rest sooner than others, but never in the picture.
        [Test]
        public void PeopleAtHome_SleepSooner_ButOutsideThePicture()
        {
            Assert.IsTrue(EnemySleep.ShouldSleep(false, true, 31f, true));
            Assert.IsFalse(EnemySleep.ShouldSleep(false, true, 31f));
            Assert.IsTrue(EnemySleep.ShouldSleep(true, true, 27f, true));
            Assert.IsFalse(EnemySleep.ShouldSleep(true, true, 25f, true));
            Assert.IsFalse(EnemySleep.ShouldSleep(true, false, 80f, true), "somebody sent him somewhere");
            Assert.Less(EnemySleep.HomeWakeWithin, EnemySleep.HomeSleepFrom);
            // half the picture of the widest view on a long phone, from corner to corner on the ground
            float high = Dustline.CameraRig.RaidView.Farthest, wide = high * 2.3f;
            Assert.Greater(EnemySleep.HomeWakeWithin, new Vector2(wide, high * 2f).magnitude);
        }

        [Test]
        public void ABodyAtHome_HoldsLittle()
        {
            var item = ScriptableObject.CreateInstance<Dustline.Loot.ItemDefinition>();
            try
            {
                int Kept(Dustline.Economy.LootSource source)
                {
                    var random = new System.Random(1);
                    int kept = 0;
                    for (int i = 0; i < 2000; i++)
                    {
                        var rolled = new List<Dustline.Loot.ItemStack> { new Dustline.Loot.ItemStack(item, 1) };
                        Dustline.Economy.LootLevels.Apply(rolled, Dustline.Economy.LootLevels.Get(1), source, 0, null, random);
                        kept += rolled.Count;
                    }
                    return kept;
                }
                Assert.Less(Kept(Dustline.Economy.LootSource.Home), Kept(Dustline.Economy.LootSource.Body) * 0.6f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void WhoeverHides_NoticesNobodyUntilHeIsInside()
        {
            var go = new GameObject("Hider");
            try
            {
                var rest = go.AddComponent<EnemyRest>();
                bool outside = true;
                rest.Unaware = () => outside;
                Assert.AreEqual(0f, rest.Sight(10f));
                outside = false;
                Assert.Greater(rest.Sight(10f), 0f);
                outside = true;
                rest.Rise();
                Assert.AreEqual(10f, rest.Sight(10f), "once he is up he is like all others");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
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

        // there are no houses under the ground
        static readonly string[] MapIds = RaidMaps.All.Where(m => m.Available && m.Id != MinePlan.MapId).Select(m => m.Id).ToArray();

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
                    // the distances leave enough of them, or the share of DifficultyRules is only a wish (no level but the first
                    // ones, no locks; the depot and the quarry have a handful of buildings)
                    if (houses.Count < 20)
                        continue;
                    bool easy = id == "valeria";
                    float apart = easy ? IndoorPlan.EasyApart : IndoorPlan.Apart;
                    var taken = new List<Vector3>();
                    foreach (Houses.House h in open)
                        if (Vector2.Distance(new Vector2(h.Centre.x, h.Centre.z), start) >= (easy ? IndoorPlan.EasyFromStart : IndoorPlan.FromStart) && ArrivalPlan.ClearOf(h.Centre, taken, apart))
                            taken.Add(h.Centre);
                    Assert.GreaterOrEqual(taken.Count, houses.Count * 0.33f, $"{id} from {start}: homes far enough apart");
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
