using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The pieces of a fence belong together (Orhan, 24.12.: "die fence sind einzeln aber müssen zusammen").
    public class FenceRunTests
    {
        static readonly string[] pieces = { "Fence_Wire", "Fence_Wood", "Fence_Rural", "Wall_Garden", "Wall_Stone", "Hedge" };

        [Test]
        public void ARunOfAnyLength_HasItsPostsOnTopOfEachOther()
        {
            foreach (string piece in pieces)
                for (float length = 1.6f; length < 30f; length += 0.35f)
                {
                    var spots = new List<PropSpot>();
                    var from = new Vector2(3f, -7f);
                    Vector2 to = from + new Vector2(0.6f, 0.8f) * length;
                    FenceRun.Lay(spots, piece, ValeriaKit.Info(piece).Size.x, from, to);
                    Vector2 post = from;
                    foreach (PropSpot spot in spots)
                    {
                        FenceRun.Ends(spot, out Vector2 a, out Vector2 b);
                        Vector2 near = Vector2.Distance(a, post) < Vector2.Distance(b, post) ? a : b;
                        Assert.That(Vector2.Distance(near, post), Is.LessThan(0.01f), $"{piece}, {length} m");
                        post = near == a ? b : a;
                        Assert.That(spot.Stretch, Is.InRange(0.55f, 1.26f), $"{piece}, {length} m");
                    }
                    Assert.That(Vector2.Distance(post, to), Is.LessThan(0.01f), $"{piece} reaches the end of {length} m");
                }
        }

        [Test]
        public void SmallGapsClose_CornersMeet_GatesStay()
        {
            var spots = new List<PropSpot>
            {
                FenceRun.Piece("Fence_Wire", new Vector2(0f, 0f), new Vector2(2f, 0f)), FenceRun.Piece("Fence_Wire", new Vector2(2.3f, 0f), new Vector2(4.2f, 0f)),
                // a corner that is not quite one
                FenceRun.Piece("Fence_Wire", new Vector2(4.5f, 0.3f), new Vector2(4.5f, 2.2f)),
                // beyond a gate of 1.5 m
                FenceRun.Piece("Fence_Wire", new Vector2(4.5f, 3.7f), new Vector2(4.5f, 5.6f)),
            };
            Assert.AreEqual(4, FenceRun.Gaps(spots).Count);
            FenceRun.Join(spots);
            Assert.IsEmpty(FenceRun.Gaps(spots));
            FenceRun.Ends(spots[2], out Vector2 a, out Vector2 b);
            Assert.That(Mathf.Min(Vector2.Distance(a, new Vector2(4.5f, 0f)), Vector2.Distance(b, new Vector2(4.5f, 0f))), Is.LessThan(0.01f), "the corner post");
            FenceRun.Ends(spots[3], out a, out b);
            Assert.That(Mathf.Min(a.y, b.y), Is.EqualTo(3.7f).Within(0.01f), "the gate stays open");
        }

        // On every map whose fences are made of single pieces: no end stands just short of its neighbour.
        [Test]
        public void NoMap_HasASmallGapInAFence()
        {
            var maps = new Dictionary<string, List<PropSpot>>
            {
                { "Valeria", With(ValeriaDressing.Generate(), ValeriaLayout.Props.Select(p => new PropSpot(p.Piece, p.Position, p.Yaw))) },
                { "Suburbs", With(SuburbsDressing.Generate(), SuburbsDressing.Stories()) },
                { "Harvest Fields", With(HarvestDressing.Generate(), HarvestLayout.Props.Select(p => new PropSpot(p.Piece, p.Position, p.Yaw))) },
                { "Depot", With(DepotDressing.Generate(), DepotLayout.Props.Select(p => new PropSpot(p.Piece, p.Position, p.Yaw))) },
                { "Forest", ForestDressing.Generate() }, { "Quarry", QuarryDressing.Generate() },
            };
            var gaps = new List<string>();
            foreach (var map in maps)
            {
                Assert.IsTrue(map.Value.Any(s => FenceRun.IsLine(s.Piece)), map.Key);
                gaps.AddRange(FenceRun.Gaps(map.Value).Select(g => map.Key + ": " + g));
            }
            Assert.IsEmpty(gaps, string.Join("\n", gaps));
        }

        // Checkpoint Zero and Rust Harbor lay theirs in lines of 4 m pieces that join themselves: two lines meet or leave a gate.
        [Test]
        public void TheLongFences_MeetAtTheirCorners()
        {
            var lines = CheckpointLayout.Fences.Select(f => ("checkpoint", f.From, f.To)).Concat(HarborLayout.Fences.Select(f => ("harbor", f.From, f.To))).ToArray();
            var bad = new List<string>();
            for (int i = 0; i < lines.Length; i++)
                foreach (Vector2 end in new[] { lines[i].From, lines[i].To })
                {
                    float near = float.MaxValue;
                    for (int k = 0; k < lines.Length; k++)
                        if (k != i && lines[k].Item1 == lines[i].Item1)
                            near = Mathf.Min(near, MapBorder.Distance(end, lines[k].From, lines[k].To));
                    if (near > 0.06f && near < 1.2f)
                        bad.Add($"{lines[i].Item1}: {end}, {near:0.00} m short");
                }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        static List<PropSpot> With(List<PropSpot> spots, IEnumerable<PropSpot> more)
        {
            spots.AddRange(more);
            return spots;
        }
    }
}
