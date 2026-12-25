using System.Collections.Generic;
using Dustline.Raid;
using Dustline.World;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The floor plan of Signal Mountain: nothing hides the player, every place stands level and can be walked to.
    public class SignalPlanTests
    {
        [Test]
        public void Edges_OnlyRunSouthwards_AndNeverCross()
        {
            foreach (Vector2[] line in SignalPlan.Edges)
                for (int i = 1; i < line.Length; i++)
                {
                    Assert.Greater(line[i].x, line[i - 1].x);
                    Assert.LessOrEqual(line[i].y, line[i - 1].y);
                }
            for (float x = -SignalPlan.Half; x <= SignalPlan.Half; x += 1f)
                for (int k = 1; k < SignalPlan.Edges.Length; k++)
                    Assert.GreaterOrEqual(SignalPlan.EdgeAt(k, x), SignalPlan.EdgeAt(k - 1, x), $"edge {k} at x {x}");
        }

        [Test]
        public void Places_StandLevel_InsideTheMap_WithRoomBetween()
        {
            foreach (SignalPlan.Place p in SignalPlan.Places)
            {
                Assert.LessOrEqual(Mathf.Max(Mathf.Abs(p.Center.x), Mathf.Abs(p.Center.y)) + p.Radius, SignalPlan.Half - 2f, p.Zone.ToString());
                for (int i = 0; i < 72; i++)
                {
                    Vector2 at = p.Center + new Vector2(Mathf.Cos(i * 5f * Mathf.Deg2Rad), Mathf.Sin(i * 5f * Mathf.Deg2Rad)) * (p.Radius * (1 + i % 3) / 3f);
                    Assert.AreEqual(p.Ground.y, SignalPlan.GroundAt(at.x, at.y), 0.01f, $"{p.Zone} at {at}");
                }
                foreach (SignalPlan.Place other in SignalPlan.Places)
                    if (other.Zone != p.Zone)
                        Assert.Greater(Vector2.Distance(p.Center, other.Center), p.Radius + other.Radius + 3f, $"{p.Zone} and {other.Zone}");
            }
        }

        [Test]
        public void Ramps_JoinTheirLevels_ThreeForEach()
        {
            var perLevel = new int[SignalPlan.Levels];
            foreach (SignalPlan.Ramp r in SignalPlan.Ramps)
            {
                Vector3 foot = r.At(-1.5f), top = r.At(SignalPlan.Ramp.Length + 1.5f);
                Assert.AreEqual(r.Level * Storeys.Height, SignalPlan.GroundAt(foot.x, foot.z), 0.01f, r.Id + " foot");
                Assert.AreEqual((r.Level + 1) * Storeys.Height, SignalPlan.GroundAt(top.x, top.z), 0.01f, r.Id + " top");
                perLevel[r.Level]++;
            }
            for (int level = 0; level < SignalPlan.Levels - 1; level++)
                Assert.GreaterOrEqual(perLevel[level], 3, $"ways up from level {level}");
        }

        [Test]
        public void EveryPlace_CanBeWalkedTo()
        {
            const int Edge = 117;
            Vector2 start = SignalPlan.Of(SignalZone.PassRoad).Center;
            var from = new Vector2Int((int)start.x, (int)start.y);
            var seen = new HashSet<Vector2Int> { from };
            var open = new Queue<Vector2Int>(seen);
            Vector2Int[] steps = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (open.Count > 0)
            {
                Vector2Int at = open.Dequeue();
                foreach (Vector2Int step in steps)
                {
                    Vector2Int next = at + step;
                    if (Mathf.Abs(next.x) > Edge || Mathf.Abs(next.y) > Edge || seen.Contains(next)
                        || Mathf.Abs(SignalPlan.GroundAt(next.x, next.y) - SignalPlan.GroundAt(at.x, at.y)) > 0.6f)
                        continue;
                    seen.Add(next);
                    open.Enqueue(next);
                }
            }
            foreach (SignalPlan.Place p in SignalPlan.Places)
                Assert.IsTrue(seen.Contains(new Vector2Int((int)p.Center.x, (int)p.Center.y)), p.Zone.ToString());
        }

        [Test]
        public void TheTopLevel_CountsAsAStoreyOfItsOwn()
        {
            Storeys.Register(SignalPlan.Levels - 1);
            try
            {
                Assert.AreEqual(SignalPlan.Levels - 1, Storeys.FloorOf(SignalPlan.Of(SignalZone.Studio).Ground.y));
            }
            finally
            {
                Storeys.Unregister();
            }
        }
    }
}
