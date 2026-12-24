using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class PondTests
    {
        static readonly Pond[] ponds = { Pond.Valeria, Pond.Suburbs };

        // No straight edge: along the shore the direction never stays the same for long, and all of it lies in its area.
        [Test]
        public void Shore_BendsEverywhere_AndStaysInItsArea()
        {
            foreach (Pond pond in ponds)
            {
                var shore = Enumerable.Range(0, 180).Select(i => pond.Shore(i * Mathf.PI / 90f, 0f)).ToArray();
                foreach (Vector2 p in shore)
                    Assert.IsTrue(pond.Area.Contains(p), $"{p} leaves {pond.Area}");
                float straight = 0f, longest = 0f;
                for (int i = 0; i < shore.Length * 2; i++)
                {
                    Vector2 a = shore[i % 180], b = shore[(i + 1) % 180], c = shore[(i + 2) % 180];
                    straight = Vector2.Angle(b - a, c - b) < 0.25f ? straight + (c - b).magnitude : 0f;
                    longest = Mathf.Max(longest, straight);
                }
                Assert.Less(longest, 2.5f, "a straight bank");
            }
        }

        // He is stopped at the water, not half a meter before it and not in it.
        [Test]
        public void Boxes_FollowTheWater()
        {
            foreach (Pond pond in ponds)
            {
                List<Rect> boxes = pond.Strips(0.5f);
                for (float x = pond.Area.xMin; x < pond.Area.xMax; x += 0.2f)
                    for (float z = pond.Area.yMin; z < pond.Area.yMax; z += 0.2f)
                    {
                        var p = new Vector2(x, z);
                        bool blocked = boxes.Any(r => r.Contains(p));
                        Vector2 inward = (pond.Area.center - p).normalized * 0.75f;
                        if (blocked)
                            Assert.IsTrue(pond.Contains(p + inward), $"blocked on land at {p}");
                        else
                            Assert.IsFalse(pond.Contains(p - inward), $"open in the water at {p}");
                    }
            }
        }

        [Test]
        public void Reeds_StandOnTheBank()
        {
            foreach (var (pond, spots) in new[] { (Pond.Valeria, ValeriaDressing.Generate()), (Pond.Suburbs, SuburbsDressing.Generate()) })
            {
                var reeds = spots.Where(s => s.Piece == "Reed_Clump").Select(s => new Vector2(s.Position.x, s.Position.z)).ToArray();
                Assert.Greater(reeds.Length, 6);
                foreach (Vector2 p in reeds)
                {
                    Assert.IsFalse(pond.Contains(p), $"{p} in the water");
                    Assert.Less(Vector2.Distance(p, pond.Beside(p, 0f)), 0.7f, $"{p} away from the water");
                }
            }
        }
    }
}
