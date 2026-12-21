using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Blocker = Dustline.Raid.SuburbsLayout.Blocker;
using FenceOpening = Dustline.Raid.SuburbsLayout.FenceOpening;
using Plot = Dustline.Raid.SuburbsLayout.Plot;
using Squad = Dustline.Raid.SuburbsLayout.Squad;

namespace Dustline.Tests
{
    public class SuburbsLayoutTests
    {
        static IEnumerable<(string label, Vector3 point)> AllPoints()
        {
            yield return ("start", SuburbsLayout.PlayerStart);
            foreach (var e in SuburbsLayout.Extractions)
                yield return ("extraction " + e.Id, e.Position);
            foreach (var s in SuburbsLayout.Squads)
                yield return ("squad " + s.Id, s.Position);
            foreach (var c in SuburbsLayout.Containers)
                yield return ($"container {c.Model} at {c.X},{c.Z}", new Vector3(c.X, 0f, c.Z));
        }

        static List<(string id, Rect rect)> Solids() =>
            SuburbsLayout.Plots.Select(p => (p.Id, p.Area))
                .Concat(SuburbsLayout.Buildings.Select(b => (b.Id, b.Footprint)))
                .Concat(SuburbsLayout.Blockers.Select(b => (b.Id, b.Area))).ToList();

        [Test]
        public void Plots_Landmarks_AndBlockers_StayInsideTheMap_AndDoNotOverlap()
        {
            var all = Solids();
            foreach (var (id, rect) in all)
            {
                Assert.GreaterOrEqual(rect.xMin, -SuburbsLayout.Half, id);
                Assert.LessOrEqual(rect.xMax, SuburbsLayout.Half, id);
                Assert.GreaterOrEqual(rect.yMin, -SuburbsLayout.Half, id);
                Assert.LessOrEqual(rect.yMax, SuburbsLayout.Half, id);
            }

            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                    Assert.IsFalse(all[i].rect.Overlaps(all[j].rect), $"{all[i].id} overlaps {all[j].id}");
        }

        // with a meter of garden (or forecourt) on every side
        [Test]
        public void EveryHouse_FitsInItsPlot()
        {
            const float margin = 1f, rounding = 0.01f;
            foreach (Plot plot in SuburbsLayout.Plots)
            {
                Vector2 half = plot.HouseSize * 0.5f;
                Rect lot = plot.Area;
                Quaternion turn = Quaternion.Euler(0f, plot.Yaw, 0f);
                foreach (var corner in new[] { new Vector3(-half.x, 0f, -half.y), new Vector3(half.x, 0f, -half.y), new Vector3(half.x, 0f, half.y), new Vector3(-half.x, 0f, half.y) })
                {
                    Vector3 p = plot.Center + turn * corner;
                    float toEdge = Mathf.Min(Mathf.Min(p.x - lot.xMin, lot.xMax - p.x), Mathf.Min(p.z - lot.yMin, lot.yMax - p.z));
                    Assert.GreaterOrEqual(toEdge, margin - rounding, $"{plot.Id}: corner {p} is too close to the edge of the plot");
                }
            }
        }

        // The lots begin where the sidewalk ends, so touching is fine (within a centimeter of rounding). Probes every meter
        // along the edges: a lot can be longer than a road is wide.
        [Test]
        public void Roads_DoNotCutIntoPlotsOrBuildings()
        {
            const float rounding = 0.01f;
            var rects = SuburbsLayout.Plots.Select(p => (p.Id, p.Area)).Concat(SuburbsLayout.Buildings.Select(b => (b.Id, b.Footprint)));
            foreach (var (id, r) in rects)
                foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                    foreach (Vector2 p in EdgeProbes(r).Append(r.center))
                        Assert.GreaterOrEqual(road.DistanceTo(p), road.Width * 0.5f + road.Sidewalk - rounding, $"road {road.Id} cuts into {id} at {p}");
        }

        static IEnumerable<Vector2> EdgeProbes(Rect r)
        {
            int across = Mathf.CeilToInt(r.width), up = Mathf.CeilToInt(r.height);
            for (int i = 0; i <= across; i++)
            {
                float x = Mathf.Lerp(r.xMin, r.xMax, (float)i / across);
                yield return new Vector2(x, r.yMin);
                yield return new Vector2(x, r.yMax);
            }

            for (int i = 0; i <= up; i++)
            {
                float z = Mathf.Lerp(r.yMin, r.yMax, (float)i / up);
                yield return new Vector2(r.xMin, z);
                yield return new Vector2(r.xMax, z);
            }
        }

        // The door is 2 to 5 m from a carriageway and looks at it; the shops on the square look at the square.
        [Test]
        public void Houses_FaceTheirStreet()
        {
            Rect square = SuburbsLayout.Patches.First(p => p.Id == "plaza").Area;
            foreach (Plot plot in SuburbsLayout.Plots)
            {
                Vector2 door = Flat(plot.Door), front = Flat(plot.Front);
                bool toStreet = SuburbsLayout.Roads.Where(r => r.Kind == RoadKind.Street).Any(r =>
                {
                    float gap = r.DistanceTo(door) - r.HalfWidth;
                    return gap >= 2f && gap <= 5f && r.DistanceTo(door + front) < r.DistanceTo(door) - 0.9f;
                });
                bool toSquare = plot.House == HouseType.Shop && square.Contains(door + front * 5f);
                Assert.IsTrue(toStreet || toSquare, $"{plot.Id}: the door at {door} looks at no street");
            }
        }

        static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        // Room for a fight and for the NavMesh: 4.5 m between buildings and blockers along every street, the lane past the
        // square, the loading way and the two passages by the gym. The fence is left out, its openings have their own test.
        [Test]
        public void MainWays_AreAtLeast4_5mWide()
        {
            var ways = SuburbsLayout.Roads.Where(r => r.Kind == RoadKind.Street || r.Id == "kirchgasse" || r.Id == "ladehof").ToList();
            // between gym and school, and past h28 and the gym to the drain
            ways.Add(new SuburbsLayout.Road("gym passage", RoadKind.Path, 4.5f, 60f, 20.25f, 77.5f, 20.25f));
            ways.Add(new SuburbsLayout.Road("drain passage", RoadKind.Path, 4.5f, 77.5f, -9f, 77.5f, 16f));

            var solids = SuburbsLayout.Plots.Select(p => (p.Id, Rect: HouseRect(p)))
                .Concat(SuburbsLayout.Buildings.Select(b => (b.Id, Rect: b.Footprint)))
                .Concat(SuburbsLayout.Blockers.Where(b => !b.Id.StartsWith("fence")).Select(b => (b.Id, Rect: b.Area))).ToList();
            foreach (SuburbsLayout.Road way in ways)
                for (float d = 0f; d <= way.Length; d += 0.5f)
                {
                    way.Sample(d, out Vector2 p, out _);
                    foreach (var (id, r) in solids)
                    {
                        var nearest = new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));
                        Assert.GreaterOrEqual(Vector2.Distance(p, nearest), 2.24f, $"{way.Id} is too narrow at {p}, {id} is in the way");
                    }
                }
        }

        // the houses stand along the axes, so a turned one is a rectangle again
        static Rect HouseRect(Plot plot)
        {
            Vector2 size = Mathf.Abs(plot.Front.x) > 0.5f ? new Vector2(plot.HouseSize.y, plot.HouseSize.x) : plot.HouseSize;
            return new Rect(Flat(plot.Center) - size * 0.5f, size);
        }

        // Orhan, 21.12.: roads never just end. Every end is at the edge, on another way, on a patch, at a door or an exit,
        // or has an EndCap.
        [Test]
        public void Roads_NeverEndInTheOpen()
        {
            IEnumerable<Vector3> doors = SuburbsLayout.Buildings.Select(b => b.DoorPoint)
                .Concat(SuburbsLayout.Plots.SelectMany(p => p.Doors));
            List<string> open = RoadEnds.OpenEnds(SuburbsLayout.Roads, SuburbsLayout.Half,
                SuburbsLayout.Patches.Select(p => p.Area), doors, SuburbsLayout.Extractions.Select(e => e.Position));
            Assert.IsEmpty(open, "ends in the open: " + string.Join(", ", open));
        }

        [Test]
        public void Road_DistanceTo_MeasuresToTheNearestSegment()
        {
            var road = new SuburbsLayout.Road("r", RoadKind.Street, 4f, 0f, 0f, 10f, 0f, 10f, 10f);
            Assert.AreEqual(3f, road.DistanceTo(new Vector2(5f, 3f)), 0.001f);
            Assert.AreEqual(2f, road.DistanceTo(new Vector2(12f, 5f)), 0.001f);
            Assert.AreEqual(5f, road.DistanceTo(new Vector2(-3f, -4f)), 0.001f);
        }

        [Test]
        public void EveryPoint_IsInsideTheMap_AndNotInsideSolidThings()
        {
            foreach (var (label, p) in AllPoints())
            {
                Assert.LessOrEqual(Mathf.Abs(p.x), SuburbsLayout.Half - 1f, label);
                Assert.LessOrEqual(Mathf.Abs(p.z), SuburbsLayout.Half - 1f, label);
                Assert.IsFalse(SuburbsLayout.IsSolid(p), label + " stands inside something solid");
            }
        }

        [Test]
        public void ThreeExtractions_AreFarApart_AndNotRightAtTheStart()
        {
            Assert.AreEqual(3, SuburbsLayout.Extractions.Length);
            foreach (var e in SuburbsLayout.Extractions)
                Assert.GreaterOrEqual(Vector3.Distance(e.Position, SuburbsLayout.PlayerStart), 15f, e.Id);

            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++)
                    Assert.GreaterOrEqual(Vector3.Distance(SuburbsLayout.Extractions[i].Position, SuburbsLayout.Extractions[j].Position), 30f);
        }

        [Test]
        public void Squads_FollowTheGdd_WithOneBossBehindTheGate()
        {
            // Build 5 (Orhan: "more enemies"): twelve in every raid, a few camps only in some
            Assert.That(SuburbsLayout.Squads.Count(s => s.Variant == null), Is.InRange(10, 14));
            Assert.That(SuburbsLayout.Squads.Count(s => s.Variant != null), Is.InRange(2, 5));
            Squad[] bosses = SuburbsLayout.Squads.Where(s => s.Boss).ToArray();
            Assert.AreEqual(1, bosses.Length);
            Assert.AreEqual(SuburbsZone.SunsetHeights, bosses[0].Zone);
            Assert.Greater(bosses[0].Position.z, SuburbsLayout.FenceZ + 1f);
            foreach (Squad s in SuburbsLayout.Squads)
            {
                Assert.IsNotEmpty(s.Members, s.Id);
                Assert.IsTrue(s.Members.All(m => m.Count > 0), s.Id);
            }
        }

        [Test]
        public void EveryZone_HasABuilding_AndAtLeastThreeContainers()
        {
            foreach (SuburbsZone zone in System.Enum.GetValues(typeof(SuburbsZone)))
            {
                Assert.IsTrue(SuburbsLayout.Buildings.Any(b => b.Zone == zone) || SuburbsLayout.Plots.Any(p => p.Zone == zone), zone + " has no building");
                Assert.GreaterOrEqual(SuburbsLayout.Containers.Count(c => c.Zone == zone), 3, zone + " has too few containers");
            }

            Assert.GreaterOrEqual(SuburbsLayout.Containers.Length, 25);
        }

        [Test]
        public void ContainerModels_AndEnemyPrefabs_Exist()
        {
            foreach (string model in SuburbsLayout.Containers.Select(c => c.Model).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Containers/Container_{model}.prefab"), model);

            foreach (string prefab in SuburbsLayout.Squads.SelectMany(s => s.Members).Select(m => m.Prefab).Distinct())
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Enemies/{prefab}.prefab"), prefab);
        }

        [Test]
        public void Patrols_HaveARound_OnFreeGround()
        {
            Assert.GreaterOrEqual(SuburbsLayout.Squads.Count(s => s.Routine == Dustline.Enemies.SquadRoutine.Patrol), 3);
            foreach (Squad s in SuburbsLayout.Squads.Where(x => x.Routine == Dustline.Enemies.SquadRoutine.Patrol))
            {
                Assert.GreaterOrEqual(s.Waypoints.Length, 2, s.Id);
                foreach (Vector3 w in s.Waypoints)
                {
                    Assert.IsFalse(SuburbsLayout.IsSolid(w), $"{s.Id} {w}");
                    Assert.IsFalse(SuburbsLayout.Plots.Any(p => p.InsideHouse(w, 0.5f)), $"{s.Id} {w} in a house");
                    Assert.LessOrEqual(Mathf.Abs(w.x), SuburbsLayout.Half - 2f, s.Id);
                    Assert.LessOrEqual(Mathf.Abs(w.z), SuburbsLayout.Half - 2f, s.Id);
                }
            }
        }

        [TestCase(SuburbsZone.Entrance, 0)]
        [TestCase(SuburbsZone.LindenAllee, 1)]
        [TestCase(SuburbsZone.Park, 1)]
        [TestCase(SuburbsZone.Supermarket, 2)]
        [TestCase(SuburbsZone.School, 2)]
        [TestCase(SuburbsZone.SunsetHeights, 3)]
        public void LootGetsBetter_DeeperIn(SuburbsZone zone, int tier)
        {
            Assert.AreEqual(tier, SuburbsLayout.LootTier(zone));
        }

        [Test]
        public void TheFence_RunsEdgeToEdge_WithAGateAndBreachesToWalkThrough()
        {
            Blocker[] fence = SuburbsLayout.Blockers.Where(b => b.Id.StartsWith("fence")).OrderBy(b => b.Area.xMin).ToArray();
            FenceOpening[] openings = SuburbsLayout.FenceOpenings;
            Assert.AreEqual(openings.Length + 1, fence.Length);
            Assert.AreEqual(1, openings.Count(o => o.Gate));
            Assert.GreaterOrEqual(openings.Length, 3, "the gate and at least two breaches");
            Assert.AreEqual(-SuburbsLayout.Half, fence[0].Area.xMin, 0.01f);
            Assert.AreEqual(SuburbsLayout.Half, fence[fence.Length - 1].Area.xMax, 0.01f);
            for (int i = 0; i < openings.Length; i++)
            {
                Assert.AreEqual(openings[i].XMin, fence[i].Area.xMax, 0.01f, openings[i].Id);
                Assert.AreEqual(openings[i].XMax, fence[i + 1].Area.xMin, 0.01f, openings[i].Id);
                Assert.GreaterOrEqual(openings[i].Width, 3f, openings[i].Id + " is too narrow to walk through");
            }
            foreach (Blocker b in fence)
                Assert.AreEqual(SuburbsLayout.FenceZ, b.Area.yMin, 0.01f);
            Assert.AreEqual(SuburbsLayout.GateWidth, openings.First(o => o.Gate).Width, 0.01f);

            Assert.Greater(SuburbsLayout.Extractions.First(e => e.Id == "rail").Position.z, fence[0].Area.yMax);
        }

        [Test]
        public void EveryBody_LiesNextToItsContainer()
        {
            var last = SuburbsLayout.Containers.Skip(SuburbsLayout.Containers.Length - SuburbsLayout.Bodies.Length).ToArray();
            for (int i = 0; i < SuburbsLayout.Bodies.Length; i++)
            {
                var (x, z, _) = SuburbsLayout.Bodies[i];
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(last[i].X, last[i].Z));
                Assert.That(d, Is.InRange(1.6f, 3f), "body " + i);
            }
        }
    }
}
