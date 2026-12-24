using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class SuburbsDressingTests
    {
        static List<PropSpot> props;

        static List<PropSpot> Props => props ??= SuburbsDressing.Generate();

        static IEnumerable<Vector3> KeepClear()
        {
            yield return SuburbsLayout.PlayerStart;
            foreach (var e in SuburbsLayout.Extractions)
                yield return e.Position;
            foreach (var s in SuburbsLayout.Squads)
                yield return s.Position;
            foreach (var c in SuburbsLayout.Containers)
                yield return new Vector3(c.X, 0f, c.Z);
        }

        [Test]
        public void SameSeed_GivesTheSameDressing_OtherSeed_ADifferentOne()
        {
            List<PropSpot> again = SuburbsDressing.Generate();
            Assert.AreEqual(Props.Count, again.Count);
            for (int i = 0; i < Props.Count; i++)
            {
                Assert.AreEqual(Props[i].Piece, again[i].Piece);
                Assert.AreEqual(Props[i].Position, again[i].Position);
            }

            List<PropSpot> other = SuburbsDressing.Generate(7);
            Assert.IsFalse(other.Select(p => p.Position).SequenceEqual(Props.Select(p => p.Position)));
        }

        [Test]
        public void EveryPiece_IsInTheKit()
        {
            foreach (PropSpot p in Props)
                Assert.IsTrue(SuburbsKit.Props.ContainsKey(p.Piece), p.Piece);
        }

        // off the carriageway; off a sidewalk too, except street-edge pieces in its outer band; the caps across a road end
        // stand on the road on purpose
        [Test]
        public void NothingStands_OnARoad()
        {
            var caps = RoadEnds.CapSpots(SuburbsLayout.Roads, false);
            foreach (PropSpot p in Props)
            {
                if (caps.Any(c => c.Piece == p.Piece && Vector3.Distance(c.Position, p.Position) < 0.01f))
                    continue;
                var flat = new Vector2(p.Position.x, p.Position.z);
                foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                {
                    float d = road.DistanceTo(flat);
                    Assert.GreaterOrEqual(d, road.HalfWidth, $"{p.Piece} at {p.Position} on {road.Id}");
                    if (road.Sidewalk > 0f && d < road.OuterHalfWidth)
                    {
                        Assert.IsTrue(SuburbsKit.IsStreetEdge(p.Piece), $"{p.Piece} at {p.Position} on the sidewalk of {road.Id}");
                        Assert.GreaterOrEqual(d, road.OuterHalfWidth - SuburbsLayout.Road.EdgeBand, $"{p.Piece} at {p.Position} in the middle of the sidewalk of {road.Id}");
                    }
                }
            }
        }

        [Test]
        public void NothingStands_NearContainersExitsSquadsOrTheStart()
        {
            foreach (PropSpot p in Props)
                foreach (Vector3 keep in KeepClear())
                    // a piece of a fence may have moved a little towards its neighbour's post (FenceRun.Join)
                    Assert.GreaterOrEqual(Vector3.Distance(Flat(p.Position), Flat(keep)), FenceRun.IsLine(p.Piece) ? 1.4f : 1.5f, $"{p.Piece} at {p.Position} too close to {keep}");
        }

        [Test]
        public void NothingStands_InAHouse_OrInFrontOfADoor()
        {
            foreach (PropSpot p in Props)
            {
                foreach (SuburbsLayout.Plot plot in SuburbsLayout.Plots)
                {
                    Assert.IsFalse(plot.InsideHouse(p.Position, 0f), $"{p.Piece} at {p.Position} inside {plot.Id}");
                    foreach (Vector3 door in plot.Doors)
                        Assert.IsFalse(InCorridor(door, plot.Front, p.Position), $"{p.Piece} at {p.Position} blocks a door of {plot.Id}");
                }

                foreach (SuburbsLayout.Building b in SuburbsLayout.Buildings)
                {
                    Assert.IsFalse(b.Footprint.Contains(new Vector2(p.Position.x, p.Position.z)), $"{p.Piece} at {p.Position} inside {b.Id}");
                    if (b.Enterable)
                        Assert.IsFalse(InCorridor(b.DoorPoint, b.Front, p.Position), $"{p.Piece} at {p.Position} blocks the door of {b.Id}");
                }
            }
        }

        [Test]
        public void TheVillage_IsFull_OfThings()
        {
            Assert.GreaterOrEqual(Props.Count(p => p.Piece.StartsWith("Fence") || p.Piece == "Hedge"), 100);
            Assert.GreaterOrEqual(Props.Count(p => p.Piece == "Lamp"), 15);
            Assert.GreaterOrEqual(Props.Count(p => p.Piece.StartsWith("Tree")), 60);
            Assert.GreaterOrEqual(Props.Count(p => p.Piece.StartsWith("Car") || p.Piece.StartsWith("Wreck")), 15);
        }

        [Test]
        public void Animals_HaveSpots_OnFreeGround()
        {
            List<LifeSpot> life = SuburbsDressing.Life();
            Assert.GreaterOrEqual(life.Count(l => l.Kind == "Cat"), 3);
            Assert.GreaterOrEqual(life.Count(l => l.Kind == "Dog"), 2);
            Assert.GreaterOrEqual(life.Count(l => l.Kind == "Crow"), 4);
            foreach (LifeSpot l in life)
                Assert.IsFalse(SuburbsLayout.IsSolid(l.Position), l.Kind + " at " + l.Position);
        }

        [Test]
        public void CarsOnTheRoads_KeepOneLaneFree()
        {
            List<PropSpot> onRoads = SuburbsDressing.OnRoads();
            Assert.GreaterOrEqual(onRoads.Count(p => p.Piece.StartsWith("Car") || p.Piece.StartsWith("Wreck")), 6);
            foreach (PropSpot p in onRoads)
            {
                Assert.IsTrue(SuburbsKit.Props.ContainsKey(p.Piece), p.Piece);
                var flat = new Vector2(p.Position.x, p.Position.z);
                foreach (SuburbsLayout.Road road in SuburbsLayout.Roads)
                    if (road.DistanceTo(flat) < road.Width * 0.5f && p.Piece != "Wreck_Van" && p.Piece != "Roadblock")
                        Assert.GreaterOrEqual(road.DistanceTo(flat), SuburbsDressing.LaneOffset - 0.05f, $"{p.Piece} at {p.Position} blocks both lanes of {road.Id}");
            }
        }

        [Test]
        public void ThePlayground_UsesTheSwingThatHangsFromItsBar()
        {
            Assert.IsTrue(Props.Any(p => p.Piece == "Swing_Fixed"));
            Assert.IsFalse(Props.Any(p => p.Piece == "Swing"), "the old swing's chains do not show, its seats float");
        }

        [Test]
        public void EveryGarden_HasAWayIn()
        {
            List<float> closed = GardenGates.ClosedGardens(Props, SuburbsDressing.Stories());
            Assert.IsEmpty(closed, "closed gardens (m2): " + string.Join(", ", closed));
        }

        [Test]
        public void Stories_StandOnFreeGround()
        {
            var problems = new List<string>();
            foreach (PropSpot p in SuburbsDressing.Stories())
            {
                Assert.IsTrue(SuburbsKit.Props.ContainsKey(p.Piece), p.Piece);
                foreach (Vector3 keep in KeepClear())
                    if (Vector3.Distance(Flat(p.Position), Flat(keep)) < 1.5f)
                        problems.Add($"{p.Piece} at {p.Position} too close to {keep}");
                if (SuburbsLayout.IsSolid(Flat(p.Position)) || SuburbsLayout.Plots.Any(plot => plot.InsideHouse(p.Position, 0.3f)))
                    problems.Add($"{p.Piece} at {p.Position} inside something solid");
                foreach (SuburbsLayout.Prop other in SuburbsLayout.Props)
                    if (Vector3.Distance(Flat(p.Position), other.Position) < 1.2f)
                        problems.Add($"{p.Piece} at {p.Position} in {other.Piece}");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        // 8 m in front of a door, 3 m wide
        static bool InCorridor(Vector3 door, Vector3 front, Vector3 p)
        {
            Vector3 d = Flat(p) - Flat(door);
            float along = Vector3.Dot(d, front);
            float side = Vector3.Cross(front, d).y;
            return along > -0.5f && along < 8f && Mathf.Abs(side) < 1.5f;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
