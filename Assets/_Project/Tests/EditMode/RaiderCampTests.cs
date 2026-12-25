using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Dustline.Tests
{
    // The raider camps and patrols (Raid/Camps): the kits can be walked through, every site is on free ground of its map and
    // away from what must stay free, and the numbers fit the difficulty.
    public class RaiderCampTests
    {
        static readonly string[] MapIds = RaidMaps.All.Where(m => m.Available).Select(m => m.Id).ToArray();

        static readonly Dictionary<string, Type> Layouts = new Dictionary<string, Type>
        {
            { "valeria", typeof(ValeriaLayout) }, { "suburbs", typeof(SuburbsLayout) }, { "fields", typeof(HarvestLayout) }, { "industrial", typeof(IndustrialLayout) },
            { "depot", typeof(DepotLayout) }, { "quarry", typeof(QuarryLayout) }, { "harbor", typeof(HarborLayout) }, { "oldtown", typeof(OldTownLayout) },
            { "forest", typeof(ForestLayout) }, { "checkpoint", typeof(CheckpointLayout) }, { "mine", typeof(MineLayout) }
        };

        // The layouts have no common type: read what they all have by name.
        static object Member(object of, Type type, params string[] names)
        {
            const BindingFlags Flags = BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance;
            foreach (string name in names)
            {
                FieldInfo field = type.GetField(name, Flags);
                if (field != null)
                    return field.GetValue(of);
                PropertyInfo property = type.GetProperty(name, Flags);
                if (property != null)
                    return property.GetValue(of);
            }
            return null;
        }

        static IEnumerable<object> List(string map, params string[] names)
        {
            var list = (System.Collections.IEnumerable)Member(null, Layouts[map], names);
            Assert.IsNotNull(list, map + ": " + names[0]);
            return list.Cast<object>();
        }

        static Vector2 At(object thing)
        {
            object at = Member(thing, thing.GetType(), "Position", "At", "Center");
            Assert.IsNotNull(at, thing.GetType().ToString());
            return at is Vector2 flat ? flat : new Vector2(((Vector3)at).x, ((Vector3)at).z);
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        static bool Upstairs(object thing)
        {
            object floor = Member(thing, thing.GetType(), "Floor", "Level");
            return floor is int i && i > 0;
        }

        // ---------- the kits ----------

        [Test]
        public void Kits_LeaveAMetreEverywhere()
        {
            foreach (CampKits.Kit kit in CampKits.All)
            {
                Assert.GreaterOrEqual(kit.Ground, kit.Reach + 0.94f, kit.Size + ": a way round the camp");
                CampKits.Piece[] solid = kit.Pieces.Append(kit.Crate).Append(kit.Siren).Where(p => CampKits.Footprint(p.Model) != Vector2.zero).ToArray();
                for (int i = 0; i < solid.Length; i++)
                {
                    Rect a = CampKits.Area(solid[i]);
                    foreach (Vector2 corner in new[] { a.min, a.max, new Vector2(a.xMin, a.yMax), new Vector2(a.xMax, a.yMin) })
                        Assert.LessOrEqual(corner.magnitude, kit.Reach + 0.01f, $"{kit.Size} {solid[i].Model}");
                    for (int k = 0; k < i; k++)
                    {
                        float gap = Gap(a, CampKits.Area(solid[k]));
                        Assert.IsTrue(gap >= 0.99f || gap > 0f && gap < 0.15f, $"{kit.Size}: {gap:0.00} m between {solid[i].Model} and {solid[k].Model}");
                    }
                    foreach (Vector2 post in kit.Posts)
                        Assert.GreaterOrEqual(Gap(a, new Rect(post, Vector2.zero)), 0.55f, $"{kit.Size}: post {post} in {solid[i].Model}");
                }
                Assert.GreaterOrEqual(kit.Posts.Length, Mathf.Min(CampPlan.MostGuards, 3 + (int)kit.Size), kit.Size + ": a post for every guard");
            }
        }

        static float Gap(Rect a, Rect b) =>
            new Vector2(Mathf.Max(0f, a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(0f, a.yMin - b.yMax, b.yMin - a.yMax)).magnitude;

        // ---------- the sites ----------

        [Test]
        public void EveryMap_HasPlacesForItsCampsAndPatrols_FromEveryStart()
        {
            // nobody camps in the tunnels of the mine, its chambers are full
            Assert.IsEmpty(CampPlan.Sites(MinePlan.MapId));
            foreach (string id in MapIds.Where(m => m != MinePlan.MapId))
            {
                RaidMap map = RaidMaps.Get(id);
                DifficultyRules.Row rules = DifficultyRules.Of(map);
                foreach (Vector2 spawn in map.Spawns)
                    for (int seed = 0; seed < 20; seed++)
                    {
                        var start = new Vector3(spawn.x, 0f, spawn.y);
                        List<CampPlan.Site> camps = CampPlan.Choose(CampPlan.Sites(id), start, new Vector3[0], new System.Random(seed));
                        Assert.GreaterOrEqual(camps.Count, rules.CampsMin, $"{id} from {spawn}");
                        for (int i = 0; i < camps.Count; i++)
                        {
                            Assert.GreaterOrEqual(Vector2.Distance(Flat(camps[i].At), spawn), CampPlan.FromStart);
                            for (int k = 0; k < i; k++)
                                Assert.GreaterOrEqual(Vector2.Distance(Flat(camps[i].At), Flat(camps[k].At)), CampPlan.Apart);
                        }
                        Assert.GreaterOrEqual(CampPlan.ChooseRounds(CampPlan.Rounds(id), start, new System.Random(seed)).Count, rules.Patrols, $"{id} from {spawn}");
                    }
            }
        }

        [Test]
        public void Valeria_HasOnlySmallOnes()
        {
            Assert.IsTrue(CampPlan.Sites("valeria").All(s => s.Size == CampSize.Small));
            Assert.AreEqual(1, DifficultyRules.Of(RaidMaps.Get("valeria")).CampsMax);
            Assert.AreEqual(0, CampPlan.Rounds("valeria").Count);
        }

        [Test]
        public void Sites_KeepAwayFromStartsExitsBossesAndQuestPlaces()
        {
            var bad = new List<string>();
            foreach (string id in MapIds)
            {
                CollectionAssert.AllItemsAreUnique(CampPlan.Sites(id).Select(s => s.Id));
                foreach (CampPlan.Site site in CampPlan.Sites(id))
                {
                    float ground = CampKits.Of(site.Size).Ground;
                    void Keep(Vector2 from, float clear, string what)
                    {
                        float distance = Vector2.Distance(Flat(site.At), from);
                        if (distance < ground + clear)
                            bad.Add($"{id} {site.Id}: {distance:0.0} m to {what}");
                    }
                    foreach (Vector2 start in RaidMaps.Get(id).Spawns)
                        Keep(start, 14f, "a start");
                    foreach (object exit in List(id, "Exits", "Extractions"))
                        Keep(At(exit), 7.5f, "an exit");
                    foreach (object squad in List(id, "Squads"))
                        if ((bool)Member(squad, squad.GetType(), "Boss"))
                            Keep(At(squad), 20f, "the boss");
                    foreach (Place place in Places.Where(p => p.map == id && p.floor == 0 && p.r > 0f && p.r < 20f))
                        Keep(new Vector2(place.x, place.z), Mathf.Min(place.r, 7f), "quest place " + place.id);
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [Test]
        public void Sites_AreOnTheMap_WithNothingOfTheLayoutOnThem()
        {
            var bad = new List<string>();
            foreach (string id in MapIds)
            {
                object half = Member(null, Layouts[id], "Half");
                float halfX = Convert.ToSingle(half ?? Member(null, Layouts[id], "HalfX")), halfZ = Convert.ToSingle(half ?? Member(null, Layouts[id], "HalfZ"));
                foreach (CampPlan.Site site in CampPlan.Sites(id))
                {
                    float ground = CampKits.Of(site.Size).Ground;
                    if (Mathf.Abs(site.At.x) + ground > halfX || Mathf.Abs(site.At.z) + ground > halfZ)
                        bad.Add($"{id} {site.Id}: off the map");
                    foreach (object crate in List(id, "Containers"))
                        if (!Upstairs(crate) && Vector2.Distance(At(crate), Flat(site.At)) < CampKits.Of(site.Size).Reach + 0.5f)
                            bad.Add($"{id} {site.Id}: a crate of the map");
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        // On the NavMesh as it was baked: all of the ground a camp needs, and the rounds in straight lines. Fails when a map was
        // built anew with something in the way (the game leaves that camp out then).
        [Test]
        public void SitesAndRounds_LieOnTheNavMesh([ValueSource(nameof(MapIds))] string id)
        {
            RaidMap map = RaidMaps.Get(id);
            string path = AssetDatabase.FindAssets("t:NavMeshData").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == map.Scene + "_NavMesh");
            Assert.IsNotNull(path, map.Scene);
            NavMesh.RemoveAllNavMeshData();
            NavMeshDataInstance mesh = NavMesh.AddNavMeshData(AssetDatabase.LoadAssetAtPath<NavMeshData>(path));
            try
            {
                var bad = new List<string>();
                foreach (CampPlan.Site site in CampPlan.Sites(id))
                    for (int i = 0; i < 17; i++)
                    {
                        // the NavMesh ends half a metre before a wall
                        float radius = CampKits.Of(site.Size).Ground - 0.6f;
                        Vector3 point = site.At + (i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * (i > 8 ? radius : radius * 0.5f));
                        if (!NavMesh.SamplePosition(point, out NavMeshHit hit, 0.7f, NavMesh.AllAreas) || Vector2.Distance(Flat(hit.position), Flat(point)) > 0.35f || Mathf.Abs(hit.position.y - site.At.y) > 0.45f)
                            bad.Add($"{site.Id}: no free ground at {point}");
                    }
                foreach (Vector3[] round in CampPlan.Rounds(id))
                    for (int i = 0; i < round.Length; i++)
                    {
                        Vector3 to = round[(i + 1) % round.Length];
                        if (!NavMesh.SamplePosition(round[i], out NavMeshHit from, 1f, NavMesh.AllAreas) || NavMesh.Raycast(from.position, to, out NavMeshHit _, NavMesh.AllAreas))
                            bad.Add($"round: {round[i]} to {to} is not free");
                    }
                Assert.IsEmpty(bad, string.Join("\n", bad));
            }
            finally
            {
                mesh.Remove();
            }
        }

        [Test]
        public void Rounds_StayAwayFromStartsBossesAndMines()
        {
            foreach (string id in MapIds)
                foreach (Vector3[] round in CampPlan.Rounds(id))
                    for (int i = 0; i < round.Length; i++)
                    {
                        Vector3 to = round[(i + 1) % round.Length];
                        for (float t = 0f; t < 1f; t += 0.05f)
                        {
                            Vector2 at = Flat(Vector3.Lerp(round[i], to, t));
                            foreach (Vector2 start in RaidMaps.Get(id).Spawns)
                                Assert.GreaterOrEqual(Vector2.Distance(at, start), CampPlan.RoundFromStart, $"{id} {round[i]}: a start");
                            foreach (object squad in List(id, "Squads"))
                                if ((bool)Member(squad, squad.GetType(), "Boss"))
                                    Assert.GreaterOrEqual(Vector2.Distance(at, At(squad)), 24f, $"{id} {round[i]}: the boss");
                        }
                        Assert.IsFalse(ArrivalPlan.Dangerous(id, round[i], to), $"{id} {round[i]}: mines");
                    }
        }

        [Serializable]
        sealed class Place
        {
            public string id = "", map = "";
            public float x = 0f, z = 0f, r = 0f;
            public int floor = 0;
        }

        [Serializable]
        sealed class PlaceFile
        {
            public Place[] places = new Place[0];
        }

        static Place[] Places => JsonUtility.FromJson<PlaceFile>(File.ReadAllText("Assets/_Project/Resources/Quests/quests.places.json")).places;

        // ---------- who ----------

        [Test]
        public void Guards_GetMoreWithSizeAndDifficulty_ButNeverAPile()
        {
            var random = new System.Random(11);
            foreach (RaidDifficulty difficulty in Enum.GetValues(typeof(RaidDifficulty)))
            {
                DifficultyRules.Row rules = DifficultyRules.Of(difficulty);
                foreach (CampSize size in Enum.GetValues(typeof(CampSize)))
                    for (int i = 0; i < 100; i++)
                    {
                        List<string> guards = CampPlan.Guards(size, rules, random);
                        Assert.AreEqual(Mathf.Min(CampPlan.MostGuards, 2 + (int)size + rules.CampGuards), guards.Count);
                        Assert.IsTrue(guards.Any(g => !EnemyRoster.Specialists.Contains(g) && g != EnemyRoster.CampChief), "at least one plain man");
                        string[] special = guards.Where(EnemyRoster.Specialists.Contains).ToArray();
                        CollectionAssert.AllItemsAreUnique(special);
                        CollectionAssert.DoesNotContain(guards, EnemyRoster.Scavenger);
                        Assert.AreEqual(difficulty >= RaidDifficulty.Hard && size != CampSize.Small, guards.Contains(EnemyRoster.CampChief), $"{difficulty} {size}");
                        List<string> patrol = CampPlan.Patrol(rules, random);
                        Assert.AreEqual(rules.PatrolSize, patrol.Count);
                    }
            }
        }

        // Fullest map, most camps, longest patrols: still within what a phone and the player can take.
        [Test]
        public void TheMostEnemies_FitTheMap()
        {
            foreach (string id in MapIds)
            {
                RaidMap map = RaidMaps.Get(id);
                DifficultyRules.Row rules = DifficultyRules.Of(map);
                int camps = CampPlan.Sites(id).Select(s => Mathf.Min(CampPlan.MostGuards, 2 + (int)s.Size + rules.CampGuards)).OrderByDescending(n => n).Take(rules.CampsMax).Sum();
                Assert.LessOrEqual(map.EnemiesMax + camps, rules.Most + 1, id + ": every camp gets its guards");
                // the stronghold stands in for one camp, the houses take what is left
                Assert.LessOrEqual(map.EnemiesMax + rules.FortMen + Mathf.Max(0, rules.CampsMin - 1) * 3, rules.Most, id + ": the stronghold and a few camps");
                Assert.LessOrEqual(rules.Most, 48, id);
            }
        }

        [Test]
        public void TheAlarm_BlinksFasterAndFaster()
        {
            Assert.Greater(CampAlarm.Blink(0f), CampAlarm.Blink(0.5f));
            Assert.Greater(CampAlarm.Blink(0.5f), CampAlarm.Blink(1f));
        }

        // ---------- content (after Dustline > Build Raider Camps) ----------

        [Test]
        public void Content_EverySizeIsReady()
        {
            var content = Resources.Load<RaiderCampContent>("Camps/RaiderCampContent");
            if (content == null)
                Assert.Ignore("Run Dustline > Build Raider Camps first.");
            foreach (CampKits.Kit kit in CampKits.All)
            {
                GameObject camp = content.Camp(kit.Size);
                Assert.IsNotNull(camp, kit.Size.ToString());
                Assert.LessOrEqual(camp.GetComponentsInChildren<MeshRenderer>(true).Length, 2, kit.Size + ": draw calls");
                Assert.GreaterOrEqual(camp.GetComponentsInChildren<BoxCollider>(true).Length, kit.Pieces.Count(p => CampKits.Footprint(p.Model) != Vector2.zero), kit.Size.ToString());
                Assert.AreEqual(kit.Ground, camp.GetComponent<ScatterBlocker>().Radius, 0.01f);
                // the kit's numbers are those of the models
                foreach (BoxCollider box in camp.GetComponentsInChildren<BoxCollider>(true))
                    Assert.LessOrEqual(new Vector2(Mathf.Abs(box.center.x) + box.size.x * 0.5f, Mathf.Abs(box.center.z) + box.size.z * 0.5f).magnitude, kit.Reach + 0.1f, kit.Size + " " + box.center);
                Assert.IsNotNull(content.Crate(kit.Size).GetComponent<Dustline.Loot.LootContainer>().Definition, kit.Size.ToString());
            }
            Assert.IsNotNull(content.siren.GetComponent<BoxCollider>());
        }
    }
}
