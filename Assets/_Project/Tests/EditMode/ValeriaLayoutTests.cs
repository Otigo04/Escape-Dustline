using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class ValeriaLayoutTests
    {
        static IEnumerable<(string what, Vector3 at)> Points()
        {
            yield return ("start", ValeriaLayout.PlayerStart);
            foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                yield return ("exit " + e.Id, e.Position);
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
            {
                yield return ("squad " + s.Id, s.Position);
                foreach (Vector3 w in s.Waypoints)
                    yield return ($"squad {s.Id} waypoint", w);
            }
            foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers)
                yield return ($"container {c.Model} {c.X},{c.Z}", c.Position);
        }

        [Test]
        public void Size_BetweenTheOldMapAndTheSuburbs()
        {
            Assert.That(ValeriaLayout.Half * 2f, Is.InRange(100f, 120f));
        }

        [Test]
        public void EverythingLiesInsideTheMap_AndNotInSomethingSolid()
        {
            foreach (var (what, at) in Points())
            {
                Assert.That(Mathf.Abs(at.x), Is.LessThan(ValeriaLayout.Half - 1f), what);
                Assert.That(Mathf.Abs(at.z), Is.LessThan(ValeriaLayout.Half - 1f), what);
                Assert.IsFalse(ValeriaLayout.IsSolid(at), what + " lies in a blocker or a closed building");
            }
        }

        // Orhan, 21.12.: roads never just end (Obergasse and Teichweg in the draft). Every end is at the edge, on another
        // way, on a patch, at a door or an exit, or has an EndCap.
        [Test]
        public void Roads_NeverEndInTheOpen()
        {
            List<string> open = RoadEnds.OpenEnds(ValeriaLayout.Roads, ValeriaLayout.Half,
                ValeriaLayout.Patches.Select(p => p.Area), ValeriaLayout.Structures.SelectMany(s => s.Doors),
                ValeriaLayout.Exits.Select(e => e.Position));
            Assert.IsEmpty(open, "ends in the open: " + string.Join(", ", open));
        }

        // the outline of a (turned) footprint, a point every half meter
        static IEnumerable<Vector3> Outline(ValeriaLayout.Structure s)
        {
            Quaternion turn = Quaternion.Euler(0f, s.Yaw, 0f);
            Vector2 half = s.Size * 0.5f;
            for (float x = -half.x; x <= half.x; x += 0.5f)
            {
                yield return s.Center + turn * new Vector3(x, 0f, -half.y);
                yield return s.Center + turn * new Vector3(x, 0f, half.y);
            }
            for (float z = -half.y; z <= half.y; z += 0.5f)
            {
                yield return s.Center + turn * new Vector3(-half.x, 0f, z);
                yield return s.Center + turn * new Vector3(half.x, 0f, z);
            }
        }

        // Real rectangles since layout B: rows built onto each other are wanted (store and house_well, the town houses),
        // the old test with circles around the footprints forbade them. At least half a meter between two walls.
        [Test]
        public void Structures_DoNotOverlap()
        {
            var bad = new List<string>();
            foreach (ValeriaLayout.Structure a in ValeriaLayout.Structures)
                foreach (ValeriaLayout.Structure other in ValeriaLayout.Structures)
                    if (a != other && Outline(a).Any(p => other.Inside(p, 0.49f)))
                        bad.Add($"{a.Id} and {other.Id}");
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        // The store stood on the country road and the guard post on two tracks (until layout B).
        [Test]
        public void Structures_StandBesideTheRoads()
        {
            var bad = new List<string>();
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                foreach (SuburbsLayout.Road road in ValeriaLayout.Roads)
                    if (Outline(s).Any(p => road.DistanceTo(new Vector2(p.x, p.z)) < road.HalfWidth + 0.3f))
                        bad.Add($"{s.Id} on {road.Id}");
            Assert.IsEmpty(bad, string.Join(", ", bad));
        }

        // Houses look at their street. Not the farm buildings (they look at their yard), the chapel (at the square) and
        // the ruin in the orchard.
        [Test]
        public void Houses_StandAtTheirStreet()
        {
            var elsewhere = new HashSet<string> { "farmhouse", "barn", "tractor_shed", "silo", "machine_barn", "chapel", "ruin_west", "guard_booth" };
            var bad = new List<string>();
            foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures.Where(s => !elsewhere.Contains(s.Id)))
            {
                float edge = ValeriaLayout.Roads.Min(r => r.DistanceTo(new Vector2(s.Door.x, s.Door.z)) - r.HalfWidth);
                if (edge < 1.5f || edge > 5.5f)
                    bad.Add($"{s.Id} {edge:F1} m");
            }
            Assert.IsEmpty(bad, "door to the edge of the street: " + string.Join(", ", bad));
        }

        [Test]
        public void MainWays_AreWideEnough()
        {
            foreach (string id in new[] { "country_road", "village_street", "farm_lane", "post_track", "obergasse" })
                Assert.That(ValeriaLayout.Roads.First(r => r.Id == id).Width, Is.GreaterThanOrEqualTo(4.5f), id);
        }

        [Test]
        public void Walls_LeaveRoadsDoorsContainersAndPostsFree()
        {
            var bad = new List<string>();
            foreach (ValeriaLayout.WallLine wall in ValeriaLayout.Walls)
            {
                Assert.IsTrue(ValeriaKit.Known(wall.Piece), wall.Piece);
                int steps = Mathf.CeilToInt(Vector2.Distance(wall.From, wall.To) / 0.5f);
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 p = Vector2.Lerp(wall.From, wall.To, i / (float)steps);
                    var at = new Vector3(p.x, 0f, p.y);
                    string where = $"{wall.Piece} at {p.x:F1},{p.y:F1}";
                    bad.AddRange(ValeriaLayout.Roads.Where(r => r.DistanceTo(p) < r.HalfWidth).Select(r => $"{where} on {r.Id}"));
                    bad.AddRange(ValeriaLayout.Structures.Where(s => s.Inside(at, -0.1f)).Select(s => $"{where} in {s.Id}"));
                    bad.AddRange(ValeriaLayout.Structures.Where(s => s.Enterable && s.Doors.Any(d => Vector3.Distance(d, at) < 1.5f)).Select(s => $"{where} before the door of {s.Id}"));
                    bad.AddRange(ValeriaLayout.Props.Where(q => Vector3.Distance(q.Position, at) < 0.6f).Select(q => $"{where} in {q.Piece}"));
                    bad.AddRange(Points().Where(q => Vector3.Distance(q.at, at) < 0.9f).Select(q => $"{where} on {q.what}"));
                }
            }
            Assert.IsEmpty(bad, string.Join("\n", bad.Distinct()));
        }

        [Test]
        public void Containers_KeepTheirDistance_AndOnlyEnterableBuildingsHoldThem()
        {
            ValeriaLayout.ContainerSpot[] c = ValeriaLayout.Containers;
            for (int i = 0; i < c.Length; i++)
            for (int j = i + 1; j < c.Length; j++)
                Assert.That(Vector3.Distance(c[i].Position, c[j].Position), Is.GreaterThan(1.8f), $"{c[i].X},{c[i].Z} and {c[j].X},{c[j].Z}");
            Assert.That(c.Length, Is.GreaterThanOrEqualTo(25), "more containers than the old 16");
        }

        [Test]
        public void Props_StayOutOfBuildingsAndAwayFromContainersAndExits()
        {
            foreach (ValeriaLayout.Prop p in ValeriaLayout.Props)
            {
                Assert.IsTrue(ValeriaKit.Known(p.Piece), "unknown piece " + p.Piece);
                foreach (ValeriaLayout.Structure s in ValeriaLayout.Structures)
                    Assert.IsFalse(s.Inside(p.Position, 0.3f), $"{p.Piece} at {p.X},{p.Z} in {s.Id}");
                foreach (ValeriaLayout.ContainerSpot c in ValeriaLayout.Containers)
                    Assert.That(Vector3.Distance(p.Position, c.Position), Is.GreaterThan(1.5f), $"{p.Piece} at {p.X},{p.Z} on a container");
                foreach (ValeriaLayout.Exit e in ValeriaLayout.Exits)
                    Assert.That(Vector3.Distance(p.Position, e.Position), Is.GreaterThan(3f), $"{p.Piece} in exit {e.Id}");
            }
        }

        [Test]
        public void Exits_ThreeKinds_FarApart()
        {
            ValeriaLayout.Exit[] exits = ValeriaLayout.Exits;
            Assert.AreEqual(3, exits.Length);
            Assert.That(exits.Select(e => e.Rule).Distinct().Count(), Is.EqualTo(3), "one always open, one timed, one call-in");
            ValeriaLayout.Exit timed = exits.First(e => e.Rule == ExitRule.OpensAfter);
            Assert.That(timed.OpensAfter, Is.InRange(120f, 360f));
            Assert.That(timed.OpensAfter, Is.LessThan(RaidMaps.Get("valeria").Clock.Duration * 0.6f), "opens before the reinforcements");
            foreach (ValeriaLayout.Exit e in exits)
                Assert.That(Vector3.Distance(e.Position, ValeriaLayout.PlayerStart), Is.GreaterThan(40f), e.Id + " too close to the start");
        }

        [Test]
        public void Squads_ThirteenFixedGroupsAndSomeCamps_OneBossWithTwoGuards()
        {
            // Build 5 (Orhan: "more enemies"): many squads in every raid, a few camps only in some
            // 0.6.1 ("in valeria ist viel zu wenig los"): three rounds more
            Assert.That(ValeriaLayout.Squads.Count(s => s.Variant == null), Is.InRange(12, 14));
            Assert.That(ValeriaLayout.Squads.Count(s => s.Routine == SquadRoutine.Patrol), Is.GreaterThanOrEqualTo(7));
            Assert.That(ValeriaLayout.Squads.Count(s => s.Variant != null), Is.InRange(2, 6));
            Assert.IsTrue(ValeriaLayout.Squads.Where(s => s.Boss).All(s => s.Variant == null), "the boss is always there");
            ValeriaLayout.Squad[] bosses = ValeriaLayout.Squads.Where(s => s.Boss).ToArray();
            Assert.AreEqual(1, bosses.Length);
            Assert.AreEqual(ValeriaLayout.BossPrefab, bosses[0].Members[0].Prefab);
            Assert.AreEqual(2, bosses[0].Members.Skip(1).Sum(m => m.Count));
            Assert.That(ValeriaLayout.Squads.Select(s => s.Routine).Distinct().Count(), Is.EqualTo(3), "guard, camp and patrol");
            foreach (ValeriaLayout.Squad s in ValeriaLayout.Squads)
                Assert.That(Vector3.Distance(s.Position, ValeriaLayout.PlayerStart), Is.GreaterThan(25f), s.Id + " right at the start");
        }

        [Test]
        public void LootTiers_GrowAwayFromTheStart()
        {
            Assert.AreEqual(0, ValeriaLayout.LootTier(ValeriaZone.Roadside));
            Assert.AreEqual(2, ValeriaLayout.LootTier(ValeriaZone.WarlordCamp));
            foreach (ValeriaZone zone in System.Enum.GetValues(typeof(ValeriaZone)))
                Assert.IsTrue(ValeriaLayout.Containers.Any(c => c.Zone == zone), "no container in " + zone);
        }

        [Test]
        public void ReinforcementSpots_AtTheEdge_FarFromTheStart()
        {
            foreach (Vector2 spot in ValeriaLayout.ReinforcementSpots)
            {
                Assert.That(Mathf.Max(Mathf.Abs(spot.x), Mathf.Abs(spot.y)), Is.GreaterThan(ValeriaLayout.Half - 8f), spot.ToString());
                Assert.That(Vector2.Distance(spot, new Vector2(ValeriaLayout.PlayerStart.x, ValeriaLayout.PlayerStart.z)), Is.GreaterThan(30f), spot.ToString());
            }
        }

        [Test]
        public void BossMarkers_HomesComeFromTheLayouts()
        {
            Assert.That(MapBosses.HomesFor(Core.SceneNames.Raid), Is.EqualTo(ValeriaLayout.BossHomes().ToList()));
            List<Vector3> suburbs = MapBosses.HomesFor(Core.SceneNames.RaidSuburbs);
            Assert.AreEqual(1, suburbs.Count);
            Assert.AreEqual(SuburbsLayout.Squads.First(s => s.Boss).Position, suburbs[0]);
            Assert.IsEmpty(MapBosses.HomesFor(Core.SceneNames.RaidTutorial));
        }

        [Test]
        public void BossMarkers_MatchTheNearestBoss_OncePerHome()
        {
            var homes = new List<Vector3> { new Vector3(0f, 0f, 0f), new Vector3(50f, 0f, 0f), new Vector3(-80f, 0f, 0f) };
            var bosses = new List<Vector3> { new Vector3(48f, 1f, 2f), new Vector3(1f, 1f, 1f), new Vector3(3f, 1f, 0f) };
            Assert.That(MapBosses.Match(homes, bosses), Is.EqualTo(new[] { 1, 0, -1 }));
            Assert.That(MapBosses.Match(homes, new List<Vector3>()), Is.EqualTo(new[] { -1, -1, -1 }));
        }
    }
}
