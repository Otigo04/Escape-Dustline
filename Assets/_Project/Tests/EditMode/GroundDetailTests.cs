using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class GroundDetailTests
    {
        static IEnumerable<GroundDetail.Map> Maps() => new[] { GroundDetail.Suburbs(), GroundDetail.Valeria() };

        [Test]
        public void SameSeed_GivesTheSameMarks_InsideTheMap()
        {
            foreach (GroundDetail.Map map in Maps())
            {
                List<GroundSpot> a = GroundDetail.Generate(map, 5), b = GroundDetail.Generate(map, 5);
                Assert.Greater(a.Count, 300);
                Assert.IsTrue(a.Select(s => s.Position).SequenceEqual(b.Select(s => s.Position)));
                Assert.IsTrue(a.All(s => Mathf.Abs(s.Position.x) < map.Half && Mathf.Abs(s.Position.y) < map.Half));
            }
        }

        // every triangle looks up (else the camera would not see it) and lies flat at the height of its mark
        [Test]
        public void EveryShape_FacesUp()
        {
            foreach (GroundMark mark in System.Enum.GetValues(typeof(GroundMark)))
            {
                var spot = new GroundSpot(mark, new Vector2(3f, -4f), 0.01f, 37f, new Vector2(1.2f, 2f), 99);
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                GroundDetail.Shape(spot, vertices, triangles);
                Assert.Greater(triangles.Count, 0, mark.ToString());
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    Vector3 a = vertices[triangles[i]], b = vertices[triangles[i + 1]], c = vertices[triangles[i + 2]];
                    Assert.Greater(Vector3.Cross(b - a, c - a).y, 0f, $"{mark}, triangle {i / 3}");
                }
                // tufts stand, everything else lies
                bool stands = mark == GroundMark.Tuft || mark == GroundMark.TuftDry;
                Assert.IsTrue(vertices.All(v => stands ? v.y >= 0.0099f && v.y < 2.5f : Mathf.Approximately(v.y, 0.01f)), mark.ToString());
            }
        }

        // two surfaces of different color at one height flicker where they overlap
        [Test]
        public void Marks_OfDifferentColor_NeverLieAtOneHeight()
        {
            foreach (GroundDetail.Map map in Maps())
            {
                List<GroundSpot> spots = GroundDetail.Generate(map, 5).Where(s => s.Mark != GroundMark.Tuft && s.Mark != GroundMark.TuftDry).ToList();
                for (int i = 0; i < spots.Count; i++)
                    for (int k = i + 1; k < spots.Count; k++)
                        Assert.IsFalse(GroundDetail.Flickers(spots[i], spots[k]), $"{spots[i].Mark} and {spots[k].Mark} at {spots[i].Position}");
            }
        }

        [Test]
        public void Patches_OfDifferentGround_NeverLieAtOneHeight()
        {
            void Check(string map, SuburbsLayout.Patch[] patches, System.Func<SuburbsLayout.Patch, float> height)
            {
                foreach (SuburbsLayout.Patch a in patches)
                    foreach (SuburbsLayout.Patch b in patches)
                        if (a != b && a.Kind != b.Kind && a.Area.Overlaps(b.Area))
                            Assert.Greater(Mathf.Abs(height(a) - height(b)), GroundDetail.LeastStep, $"{map}: {a.Id} and {b.Id}");
            }

            Check("Valeria", ValeriaLayout.Patches, p => p.Height);
            Check("Suburbs", SuburbsLayout.Patches, p => p.Height);
            // the heights of DepotBuilder
            Check("Depot", DepotLayout.Patches, p => DepotLayout.LowPatch(p) ? 0.007f : 0.0095f);
        }

        [Test]
        public void ValeriaStories_StandInNoBuildingAndOnNoContainer()
        {
            var problems = new List<string>();
            foreach (PropSpot p in ValeriaDressing.Stories())
            {
                Assert.IsTrue(ValeriaKit.Known(p.Piece), p.Piece);
                if (ValeriaLayout.Structures.Any(s => s.Inside(p.Position, 0.3f)))
                    problems.Add($"{p.Piece} at {p.Position} in a building");
                if (ValeriaLayout.Containers.Any(c => Vector3.Distance(c.Position, p.Position) < 1.5f))
                    problems.Add($"{p.Piece} at {p.Position} on a container");
                if (ValeriaLayout.Props.Any(o => Vector3.Distance(o.Position, p.Position) < 1.2f))
                    problems.Add($"{p.Piece} at {p.Position} in another prop");
            }
            foreach (LifeSpot l in ValeriaDressing.Life())
                if (ValeriaLayout.IsSolid(l.Position) || ValeriaLayout.Structures.Any(s => s.Inside(l.Position, 0.3f)))
                    problems.Add($"{l.Kind} at {l.Position} in something solid");
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
