using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Road = Dustline.Raid.SuburbsLayout.Road;

namespace Dustline.Tests
{
    // Layout B, task B3: the house types and their models, plots with a lot and a door side, sidewalks, road ends.
    public class LayoutModelTests
    {
        static IEnumerable<HouseType> AllTypes() => System.Enum.GetValues(typeof(HouseType)).Cast<HouseType>();

        static GameObject Model(HouseType type, int palette) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(SuburbsKit.PathOf(SuburbsKit.HouseModel(type, palette)));

        // points of the model's meshes in the space the placer uses at yaw 0 (the FBX root keeps its axis turn)
        static IEnumerable<Vector3> Points(GameObject model, System.Func<string, bool> named)
        {
            foreach (MeshFilter f in model.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!named(f.name) || f.sharedMesh == null)
                    continue;
                Matrix4x4 m = f.transform.localToWorldMatrix;
                foreach (Vector3 v in f.sharedMesh.vertices)
                    yield return m.MultiplyPoint3x4(v);
            }
        }

        [Test]
        public void EveryHouseType_HasFourModels()
        {
            foreach (HouseType type in AllTypes())
                for (int p = 0; p < SuburbsKit.Palettes; p++)
                    Assert.IsNotNull(Model(type, p), SuburbsKit.HouseModel(type, p));
        }

        [Test]
        public void EveryHouseType_FootprintMatchesTheModelsWalls()
        {
            foreach (HouseType type in AllTypes())
            {
                Vector2 size = SuburbsLayout.SizeOf(type);
                var walls = Points(Model(type, 0), n => n.StartsWith("Wall_")).ToList();
                Assert.IsNotEmpty(walls, type + " has no walls");
                float xMin = walls.Min(v => v.x), xMax = walls.Max(v => v.x), zMin = walls.Min(v => v.z), zMax = walls.Max(v => v.z);
                Assert.AreEqual(size.x, xMax - xMin, 0.3f, $"{type}: width of the walls");
                Assert.AreEqual(size.y, zMax - zMin, 0.3f, $"{type}: depth of the walls");
                Assert.AreEqual(0f, (xMin + xMax) * 0.5f, 0.2f, $"{type}: walls off centre in x");
                Assert.AreEqual(0f, (zMin + zMax) * 0.5f, 0.2f, $"{type}: walls off centre in z");
            }
        }

        [Test]
        public void EveryHouseType_DoorsSitWhereTheModelHasThem()
        {
            foreach (HouseType type in AllTypes())
            {
                GameObject model = Model(type, 0);
                var empties = model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Door") && !t.name.StartsWith("Door_"))
                    .Where(t => t.GetComponent<MeshFilter>() == null).Select(t => t.position).OrderBy(p => p.x).ToList();
                SuburbsLayout.HouseDoor[] doors = SuburbsLayout.DoorsOf(type);
                Assert.AreEqual(doors.Length, empties.Count, $"{type}: doors in the model");
                for (int i = 0; i < doors.Length; i++)
                    Assert.AreEqual(doors[i].X, empties[i].x, 0.15f, $"{type}: door {i}");
            }
        }

        // a door leads into the room: its opening lies in the front wall, nothing solid (COL_) stands in the way from
        // half a meter outside to a meter inside
        [Test]
        public void EveryHouseType_DoorsOpenIntoTheRoom()
        {
            foreach (HouseType type in AllTypes())
            {
                Vector2 size = SuburbsLayout.SizeOf(type);
                GameObject model = Model(type, 0);
                var solids = model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("COL_"))
                    .Select(f => TransformBounds(f.sharedMesh.bounds, f.transform.localToWorldMatrix)).ToList();
                foreach (SuburbsLayout.HouseDoor door in SuburbsLayout.DoorsOf(type))
                {
                    Assert.LessOrEqual(Mathf.Abs(door.X) + door.Width * 0.5f, size.x * 0.5f - 0.2f, $"{type}: door {door.X} leaves the wall");
                    Vector3 inside = new Vector3(door.X, 1f, size.y * 0.5f - 1f);
                    Assert.Less(Mathf.Abs(inside.x), size.x * 0.5f, type.ToString());
                    for (float z = size.y * 0.5f + 0.5f; z >= size.y * 0.5f - 1f; z -= 0.1f)
                    {
                        var probe = new Vector3(door.X, 1f, z);
                        foreach (Bounds b in solids)
                            Assert.IsFalse(b.Contains(probe), $"{type}: something solid in the door at x {door.X} (z {z:F1})");
                    }
                }
            }
        }

        static Bounds TransformBounds(Bounds b, Matrix4x4 m)
        {
            var result = new Bounds(m.MultiplyPoint3x4(b.center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                result.Encapsulate(m.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2f - Vector3.one)));
            return result;
        }

        [Test]
        public void HouseTypes_UpperFloorOnlyOnTheTwoStoreyTypes()
        {
            Assert.IsFalse(SuburbsLayout.HasUpperFloor(HouseType.Single));
            Assert.IsFalse(SuburbsLayout.HasUpperFloor(HouseType.BungalowGarage));
            Assert.IsTrue(SuburbsLayout.HasUpperFloor(HouseType.Townhouse));
            Assert.IsTrue(SuburbsLayout.HasUpperFloor(HouseType.SingleUpper));
        }

        [Test]
        public void Plot_OnALot_TurnsToItsDoorSide_AndKnowsEveryDoor()
        {
            var plot = new SuburbsLayout.Plot("t", SuburbsZone.Entrance, HouseType.BungalowGarage, 0, 10f, 20f, DoorSide.East,
                SuburbsLayout.Lot(5f, 16f, 10f, 30f));
            Assert.AreEqual(90f, plot.Yaw, 0.01f);
            Assert.AreEqual(new Rect(5f, 10f, 11f, 20f), plot.Area);
            Assert.AreEqual(new Vector3(10f, 0f, 20f), plot.Center);
            Assert.AreEqual(DoorSide.East, plot.Side);
            // the house door is 2 m west of the middle in the model; turned east that is 2 m to the north
            Assert.AreEqual(10f + 3.5f, plot.Door.x, 0.01f);
            Assert.AreEqual(20f + 2f, plot.Door.z, 0.01f);

            var terrace = new SuburbsLayout.Plot("r", SuburbsZone.Entrance, HouseType.Terrace, 0, 0f, 0f, DoorSide.South,
                SuburbsLayout.Lot(-10f, 10f, -6f, 6f));
            Assert.AreEqual(3, terrace.Doors.Length);
            Assert.IsTrue(terrace.Doors.All(d => Mathf.Abs(d.z + 4f) < 0.01f));
            Assert.AreEqual(0f, terrace.Door.x, 0.01f);
        }

        [Test]
        public void ValeriaHouse_WithAFixedYaw_HasItsDoorsWhereTheModelHasThem()
        {
            var s = ValeriaLayout.Structure.HouseAt("c", ValeriaZone.Village, HouseType.BungalowGarage, 1, 0f, 0f, 270f);
            Assert.AreEqual(270f, s.Yaw);
            Assert.AreEqual(new Vector2(15f, 7f), s.Size);
            Assert.AreEqual(-3.5f, s.Door.x, 0.01f);
            Assert.AreEqual(-2f, s.Door.z, 0.01f);
            CollectionAssert.AreEqual(new[] { -2f }, s.DoorXs);
        }

        [Test]
        public void InteriorPlanner_KeepsALaneFromEveryDoor()
        {
            var size = new Vector2(18f, 8f);
            float[] doors = { -6f, 0f, 6f };
            var wanted = Enumerable.Range(0, 12).Select(i => new InteriorPlanner.Piece("Crates_Stack", 1.4f, 1f)).ToList();
            var plan = InteriorPlanner.Plan(size, new List<Rect>(), wanted, new System.Random(3), doors);
            Assert.IsNotEmpty(plan);
            float hz = size.y * 0.5f - InteriorPlanner.WallInset;
            foreach (InteriorPlanner.Placement p in plan)
                foreach (float x in doors)
                    Assert.IsFalse(p.Area.Overlaps(new Rect(x - InteriorPlanner.DoorLane * 0.5f, 0f, InteriorPlanner.DoorLane, hz)), $"{p.Name} at {p.Center} in the lane of door {x}");
        }

        // ----- sidewalks -----

        static Road Street() => new Road("s", RoadKind.Street, 6f, 0f, -20f, 0f, 20f).WithSidewalk(1.5f);

        [Test]
        public void Road_WithoutSidewalk_KeepsTheOldBehaviour()
        {
            var road = new Road("r", RoadKind.Street, 6f, 0f, 0f, 10f, 0f);
            Assert.AreEqual(0f, road.Sidewalk);
            Assert.AreEqual(3f, road.OuterHalfWidth);
            Assert.IsFalse(road.Blocks(new Vector2(5f, 3.6f), 0.5f, false));
            Assert.IsTrue(road.Blocks(new Vector2(5f, 3.4f), 0.5f, false));
            RoadMesh.Sidewalk(road, new[] { road }, null, 1f, out Vector3[] v, out _);
            Assert.IsEmpty(v);
        }

        [Test]
        public void Sidewalk_LiesAlongsideTheCarriageway_RaisedWithACurb()
        {
            Road road = Street();
            RoadMesh.Sidewalk(road, new[] { road }, null, 1f, out Vector3[] v, out int[] t);
            Assert.IsNotEmpty(v);
            Assert.AreEqual(0, t.Length % 3);
            foreach (Vector3 p in v)
            {
                float d = road.DistanceTo(new Vector2(p.x, p.z));
                Assert.That(d, Is.InRange(road.HalfWidth - 0.01f, road.OuterHalfWidth + 0.01f), p.ToString());
                Assert.IsTrue(Mathf.Approximately(p.y, 0f) || Mathf.Approximately(p.y, Road.SidewalkTop), p.ToString());
            }

            // both sides, the top raised, and a face down to the carriageway (the curb)
            Assert.IsTrue(v.Any(p => p.x > 0f) && v.Any(p => p.x < 0f));
            Assert.IsTrue(v.Any(p => Mathf.Approximately(p.y, Road.SidewalkTop) && Mathf.Abs(Mathf.Abs(p.x) - 3f) < 0.01f));
            Assert.IsTrue(v.Any(p => Mathf.Approximately(p.y, 0f) && Mathf.Abs(Mathf.Abs(p.x) - 3f) < 0.01f));
            Assert.LessOrEqual(Road.SidewalkTop, 0.3f, "the player's step (CharacterController 0.3 m) and the NavMesh climb take it");
        }

        [Test]
        public void Sidewalk_StopsAtACrossingRoad_AndOnAPatch()
        {
            Road road = Street();
            var cross = new Road("c", RoadKind.Street, 6f, -20f, 0f, 20f, 0f);
            var square = new Rect(-10f, 12f, 20f, 10f);
            RoadMesh.Sidewalk(road, new[] { road, cross }, new[] { square }, 1f, out Vector3[] v, out _);
            Assert.IsNotEmpty(v);
            foreach (Vector3 p in v)
            {
                Assert.GreaterOrEqual(cross.DistanceTo(new Vector2(p.x, p.z)), cross.HalfWidth - 0.01f, "sidewalk on the crossing road at " + p);
                Assert.IsFalse(square.Contains(new Vector2(p.x, p.z)), "sidewalk on the square at " + p);
            }
        }

        [Test]
        public void Sidewalk_KeepsBigThingsOff_ButLetsLampsAndBinsStandAtItsOuterEdge()
        {
            Road road = Street();
            // a car or a fence: not on the sidewalk, not overlapping it
            Assert.IsTrue(road.Blocks(new Vector2(4f, 0f), 0.3f, false));
            Assert.IsTrue(road.Blocks(new Vector2(4.6f, 0f), 0.3f, false));
            Assert.IsFalse(road.Blocks(new Vector2(4.9f, 0f), 0.3f, false));
            // a lamp: in the outer band yes, at the curb or on the carriageway no
            Assert.IsFalse(road.Blocks(new Vector2(4.1f, 0f), 0.2f, true));
            Assert.IsTrue(road.Blocks(new Vector2(3.4f, 0f), 0.2f, true));
            Assert.IsTrue(road.Blocks(new Vector2(2f, 0f), 0.2f, true));
            Assert.IsTrue(SuburbsKit.IsStreetEdge("Lamp") && SuburbsKit.IsStreetEdge("Bins_Group") && SuburbsKit.IsStreetEdge("Pole_Power"));
            Assert.IsFalse(SuburbsKit.IsStreetEdge("Car_Kombi") || SuburbsKit.IsStreetEdge("Fence_Wood") || SuburbsKit.IsStreetEdge("Tree_Leaf"));
        }

        [Test]
        public void OnSidewalk_IsTrueOnlyBesideTheCarriageway()
        {
            Road road = Street();
            var roads = new[] { road };
            var patches = new SuburbsLayout.Patch[0];
            Assert.IsTrue(RoadEnds.OnSidewalk(roads, patches, new Vector2(3.8f, 0f)));
            Assert.IsFalse(RoadEnds.OnSidewalk(roads, patches, new Vector2(1f, 0f)));
            Assert.IsFalse(RoadEnds.OnSidewalk(roads, patches, new Vector2(5f, 0f)));
        }

        // ----- road ends -----

        [Test]
        public void OpenEnds_FindsAnEndInTheField_ButNotAtTheEdgeAJunctionASquareADoorOrACap()
        {
            var main = new Road("main", RoadKind.Street, 6f, -60f, 0f, 0f, 0f);
            var lane = new Road("lane", RoadKind.Path, 3f, -20f, 0f, -20f, 20f);
            var toSquare = new Road("sq", RoadKind.Path, 3f, -40f, 0f, -40f, 20f);
            var toDoor = new Road("door", RoadKind.Path, 3f, -10f, 0f, -10f, -15f);
            var capped = new Road("cap", RoadKind.Path, 3f, -30f, 0f, -30f, -20f).CapEnd(EndCap.FieldGate);
            var roads = new[] { main, lane, toSquare, toDoor, capped };
            List<string> open = RoadEnds.OpenEnds(roads, 60f, new[] { new Rect(-45f, 19f, 10f, 10f) },
                new[] { new Vector3(-10f, 0f, -17f) }, new Vector3[0]);
            CollectionAssert.AreEquivalent(new[] { "main end (0, 0)", "lane end (-20, 20)" }, open);
        }

        [Test]
        public void EndCaps_PutTheirPieceAcrossTheEnd()
        {
            var road = new Road("r", RoadKind.Path, 4f, 0f, 0f, 10f, 0f).CapEnd(EndCap.Barrier).CapStart(EndCap.TurningCircle);
            Assert.IsTrue(RoadEnds.CapSpot(road, true, false, out PropSpot spot));
            Assert.AreEqual("Roadblock", spot.Piece);
            Assert.AreEqual(9.5f, spot.Position.x, 0.01f);
            Assert.AreEqual(0f, spot.Position.z, 0.01f);
            // the piece's width (local x) runs across the road: its front looks along the road
            Assert.AreEqual(90f, spot.Yaw, 0.01f);
            Assert.IsFalse(RoadEnds.CapSpot(road, false, false, out _), "a turning circle has no piece");
            Assert.AreEqual("Fence_Rural", RoadEnds.CapPiece(EndCap.FieldGate, true));
            Assert.AreEqual("Gate_Garden", RoadEnds.CapPiece(EndCap.Gate, false));
            Assert.IsTrue(SuburbsKit.Props.ContainsKey("Gate_Garden"));
            Assert.IsTrue(RoadEnds.InTurningCircle(new[] { road }, new Vector2(-4f, 2f)));
        }

        [Test]
        public void RoadMesh_RoundEnds_BulgePastTheEnd_AndTheTurningCircleIsRound()
        {
            var points = new[] { new Vector2(0f, 0f), new Vector2(10f, 0f) };
            RoadMesh.Strip(points, 4f, true, true, out Vector3[] v, out int[] t);
            Assert.AreEqual(-2f, v.Min(p => p.x), 0.01f);
            Assert.AreEqual(12f, v.Max(p => p.x), 0.01f);
            var road = new Road("r", RoadKind.Path, 4f, 0f, 0f, 10f, 0f);
            foreach (Vector3 p in v)
                Assert.LessOrEqual(road.DistanceTo(new Vector2(p.x, p.z)), 2.01f);
            // every triangle faces up
            for (int i = 0; i < t.Length; i += 3)
                Assert.GreaterOrEqual(Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).y, 0f);

            RoadMesh.Disc(new Vector2(5f, 5f), 6f, 24, out Vector3[] dv, out int[] dt);
            Assert.AreEqual(24 * 3, dt.Length);
            foreach (Vector3 p in dv.Skip(1))
                Assert.AreEqual(6f, Vector2.Distance(new Vector2(p.x, p.z), new Vector2(5f, 5f)), 0.01f);
        }
    }
}
