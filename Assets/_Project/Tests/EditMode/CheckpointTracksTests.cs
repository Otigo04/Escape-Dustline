using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Layout = Dustline.Raid.CheckpointLayout;
using Part = Dustline.Raid.CheckpointTracks.Part;
using Track = Dustline.Raid.CheckpointTracks.Track;

namespace Dustline.Tests
{
    // The dirt tracks of Checkpoint Zero: one band from end to end, and every end leads somewhere.
    public class CheckpointTracksTests
    {
        static float Area(Vector2 a, Vector2 b, Vector2 c) => TrackMesh.Cross(b - a, c - a) * 0.5f;

        static bool Covers(List<Vector2> corners, Vector2 p)
        {
            for (int i = 0; i < corners.Count; i += 3)
            {
                Vector2 a = corners[i], b = corners[i + 1], c = corners[i + 2];
                if (TrackMesh.Cross(b - a, p - a) <= 1e-4f && TrackMesh.Cross(c - b, p - b) <= 1e-4f && TrackMesh.Cross(a - c, p - c) <= 1e-4f)
                    return true;
            }
            return false;
        }

        static float[] Same(int n, float value) => Enumerable.Repeat(value, n).ToArray();

        [Test]
        public void ABand_KeepsItsWidth_AndHasNoFolds_InBends()
        {
            foreach (Vector2[] plan in new[]
                     {
                         new[] { new Vector2(0f, 0f), new Vector2(20f, 0f) }, new[] { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 10f) },
                         new[] { new Vector2(0f, 0f), new Vector2(9f, 0f), new Vector2(2f, 5f) }, new[] { new Vector2(0f, 0f), new Vector2(4f, 0f), new Vector2(4f, 4f), new Vector2(8f, 4f), new Vector2(8f, 0f) }
                     })
            {
                Vector2[] line = TrackMesh.Curve(plan);
                Assert.AreEqual(plan[0], line[0]);
                Assert.AreEqual(plan[plan.Length - 1], line[line.Length - 1]);
                for (int i = 1; i < line.Length; i++)
                {
                    Assert.LessOrEqual((line[i] - line[i - 1]).magnitude, TrackMesh.Step * 1.35f, "a hole in the line");
                    // no quad turns over: its outline goes round one way
                    var quad = new[] { TrackMesh.Beside(line, i - 1, 0.8f), TrackMesh.Beside(line, i, 0.8f), TrackMesh.Beside(line, i, -0.8f), TrackMesh.Beside(line, i - 1, -0.8f) };
                    Assert.Less(Area(quad[0], quad[1], quad[2]), 0f, $"folded at {line[i]}");
                    Assert.Less(Area(quad[0], quad[2], quad[3]), 0f, $"folded at {line[i]}");
                }
                int middle = 1;
                Assert.AreEqual(1.6f, (TrackMesh.Beside(line, middle, 0.8f) - TrackMesh.Beside(line, middle, -0.8f)).magnitude, 0.01f);
            }
        }

        [Test]
        public void ABand_IsCutWhereAHoleBegins()
        {
            Vector2[] line = TrackMesh.Curve(new[] { new Vector2(0f, 0f), new Vector2(20f, 0f) });
            var hole = new List<Vector2[]> { new[] { new Vector2(8f, -5f), new Vector2(12f, -5f), new Vector2(12f, 5f), new Vector2(8f, 5f) } };
            var surface = new TrackMesh.Surface();
            TrackMesh.Band(surface, line, Same(line.Length, 1f), Same(line.Length, -1f), hole);
            float area = 0f;
            for (int i = 0; i < surface.Corners.Count; i += 3)
            {
                float one = Area(surface.Corners[i], surface.Corners[i + 1], surface.Corners[i + 2]);
                Assert.Less(one, 0f, "faces down");
                area -= one;
            }
            Assert.AreEqual(32f, area, 0.01f);
            Assert.IsFalse(surface.Corners.Any(p => p.x > 8.001f && p.x < 11.999f));
        }

        [Test]
        public void EveryWayOfThePlan_IsATrack()
        {
            List<Track> all = CheckpointTracks.All();
            foreach (Layout.SafePath path in Layout.SafePaths)
                Assert.AreEqual(1, all.Count(t => t.Id == path.Id), path.Id);
            foreach (SuburbsLayout.Road way in Layout.Ways.Where(w => w.Kind == RoadKind.Path))
                Assert.AreEqual(1, all.Count(t => t.Id == way.Id), way.Id);
        }

        // earth and a lighter lane below every step, only paved ground has none
        [Test]
        public void NoTrackHasAGap()
        {
            List<Track> all = CheckpointTracks.All();
            Dictionary<Part, TrackMesh.Surface> flat = CheckpointTracks.Flat(all);
            foreach (Track track in all)
            {
                float length = TrackMesh.Length(track.Line), step = length / (track.Line.Length - 1);
                for (int i = 0; i < track.Line.Length; i++)
                {
                    float d = i * step;
                    if (track.From == CheckpointTracks.End.Fade && d < 4f || track.To == CheckpointTracks.End.Fade && length - d < 4f)
                        continue;
                    Vector2 lane = TrackMesh.Beside(track.Line, i, track.Lane);
                    if (new[] { track.Line[i], lane }.Select(Layout.GroundAt).Any(kind => new[] { Layout.GroundKind.Road, Layout.GroundKind.Concrete, Layout.GroundKind.Cobbles, Layout.GroundKind.Paving, Layout.GroundKind.Quay }.Contains(kind)))
                        continue;
                    Assert.IsTrue(Covers(flat[Part.Soil].Corners, track.Line[i]), $"{track.Id} has no earth at {track.Line[i]}");
                    Assert.IsTrue(Covers(flat[Part.Mud].Corners, lane), $"{track.Id} has no lane at {track.Line[i]}");
                }
            }
        }

        [Test]
        public void NothingIsFolded_AndNoEarthLiesOnTheRoad()
        {
            List<Track> all = CheckpointTracks.All();
            foreach (List<Vector2> corners in CheckpointTracks.Flat(all).Values.Append(CheckpointTracks.Worn(all, true)).Append(CheckpointTracks.Worn(all, false)).Select(s => s.Corners))
                for (int i = 0; i < corners.Count; i += 3)
                {
                    Assert.Less(Area(corners[i], corners[i + 1], corners[i + 2]), 0f);
                    Vector2 middle = (corners[i] + corners[i + 1] + corners[i + 2]) / 3f;
                    Assert.AreNotEqual(Layout.GroundKind.Road, Layout.GroundAt(middle), middle.ToString());
                }
        }

        // the ends do what their name says
        [Test]
        public void EveryEnd_LeadsSomewhere()
        {
            List<Track> all = CheckpointTracks.All();
            foreach (Track track in all)
                foreach (bool first in new[] { true, false })
                {
                    Vector2 at = first ? track.Line[0] : track.Line[track.Line.Length - 1];
                    switch (first ? track.From : track.To)
                    {
                        case CheckpointTracks.End.Track:
                            Assert.IsTrue(all.Any(o => o != track && o.Distance(at) < o.Lane + 0.45f), $"{track.Id} misses its junction at {at}");
                            break;
                        case CheckpointTracks.End.Outside:
                            Assert.IsTrue(Mathf.Abs(at.x) > Layout.HalfX || Mathf.Abs(at.y) > Layout.HalfZ, $"{track.Id} {at}");
                            break;
                        case CheckpointTracks.End.Fade:
                            Assert.Greater(TrackMesh.Length(track.Line), 8f, $"{track.Id} is only a stub");
                            break;
                    }
                }
        }

        // whoever walks on the earth between the mines is safe: no mine is ever laid there
        [Test]
        public void InTheMineFields_TheEarthKeepsToTheSafePaths()
        {
            foreach (Vector2 p in CheckpointTracks.Flat(CheckpointTracks.All())[Part.Soil].Corners)
                if (CheckpointPlan.MineFields.Any(f => f.Contains(p)))
                    Assert.IsFalse(BorderMineRules.OffThePaths(p), $"earth where a mine may lie at {p}");
        }

        [Test]
        public void TheyAreCheap()
        {
            List<Track> all = CheckpointTracks.All();
            int triangles = CheckpointTracks.Worn(all, true).Triangles + CheckpointTracks.Worn(all, false).Triangles + CheckpointTracks.Flat(all).Values.Sum(s => s.Triangles) + CheckpointTracks.Standing(all).Values.Sum(p => p.Triangles);
            Assert.LessOrEqual(triangles, CheckpointTracks.MostTriangles);
        }
    }
}
