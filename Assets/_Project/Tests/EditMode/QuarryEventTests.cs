using System;
using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The five events of Kestrel Quarry: when they come and what they promise.
    public class QuarryEventTests
    {
        const float Step = 1f / 30f;

        [Test]
        public void Plan_HasTwoDifferentEvents_InTheirWindows_AndAllFiveComeUp()
        {
            var seen = new HashSet<QuarryEvent>();
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedQuarryEvent[] plan = QuarryEventPlan.Roll(seed, 1200f), again = QuarryEventPlan.Roll(seed, 1200f);
                Assert.AreEqual(2, plan.Length);
                Assert.AreNotEqual(plan[0].Kind, plan[1].Kind, $"seed {seed}");
                Assert.That(plan[0].At, Is.InRange(QuarryEventPlan.FirstFrom * 1200f, QuarryEventPlan.FirstTo * 1200f));
                Assert.That(plan[1].At, Is.InRange(QuarryEventPlan.LastFrom * 1200f, QuarryEventPlan.LastTo * 1200f));
                Assert.AreEqual(plan[0].Kind, again[0].Kind);
                Assert.AreEqual(plan[1].At, again[1].At);
                seen.Add(plan[0].Kind);
                seen.Add(plan[1].Kind);
            }
            Assert.AreEqual(Enum.GetValues(typeof(QuarryEvent)).Length, seen.Count);
        }

        [Test]
        public void EveryEvent_HasItsOwnBannerAndLabel()
        {
            var banners = new HashSet<string>();
            var labels = new HashSet<string>();
            foreach (QuarryEvent kind in Enum.GetValues(typeof(QuarryEvent)))
            {
                Assert.IsTrue(banners.Add(QuarryEventPlan.Banner(kind)));
                Assert.IsTrue(labels.Add(QuarryEventPlan.MapLabel(kind)));
            }
        }

        // ---------- fire in the hole ----------

        [Test]
        public void Chain_RunsTwentySeconds_AndEveryChargeIsRedBefore()
        {
            int count = QuarryLayout.ChargeChain.Length;
            Assert.AreEqual(FireInTheHole.WarnSeconds, FireInTheHole.At(0), 0.001f);
            Assert.AreEqual(FireInTheHole.Seconds, FireInTheHole.At(count - 1), 0.001f);
            for (int i = 1; i < count; i++)
                Assert.GreaterOrEqual(FireInTheHole.At(i) - FireInTheHole.At(i - 1), FireInTheHole.WarnSeconds, "one mark is enough");
        }

        // ---------- the lake ----------

        [Test]
        public void Lake_SinksStaysAndComesBack()
        {
            Assert.AreEqual(0f, LakeDrain.Drained(0f), 0.001f);
            Assert.AreEqual(1f, LakeDrain.Drained(LakeDrain.SinkSeconds), 0.001f);
            Assert.AreEqual(1f, LakeDrain.Drained(LakeDrain.SinkSeconds + LakeDrain.DrySeconds), 0.001f);
            Assert.AreEqual(0f, LakeDrain.Drained(LakeDrain.Seconds), 0.001f);
            float last = 0f;
            for (float t = 0f; t < LakeDrain.Seconds; t += Step)
            {
                Assert.Less(Mathf.Abs(LakeDrain.Drained(t) - last), 0.01f, $"{t}");
                last = LakeDrain.Drained(t);
            }
        }

        [Test]
        public void LakeCrate_StandsInTheDeep_AndIsDryWhenTheLakeIsDrained()
        {
            Vector3 crate = QuarryLayout.LakeCrate;
            Assert.Less(QuarryPlan.LakeShare(crate.x, crate.z), QuarryPlan.LakeDeep, "out of reach before");
            Assert.Less(QuarryLayout.WaterLevel - QuarryLayout.DrainDepth, crate.y + 0.9f, "not under water when drained");
        }

        // ---------- the truck ----------

        [Test]
        public void Truck_ComesDownTheWholeRoad_WithoutAJump()
        {
            Vector3 last = TruckCourse.Point(0f);
            Assert.AreEqual(8f, last.y, 0.01f);
            Assert.AreEqual(0f, TruckCourse.Point(TruckCourse.Length).y, 0.01f);
            for (float s = 0.25f; s <= TruckCourse.Length; s += 0.25f)
            {
                Vector3 at = TruckCourse.Point(s);
                Assert.Less((at - last).magnitude, 0.6f, $"{s} m");
                Assert.AreEqual(1f, TruckCourse.Way(s).magnitude, 0.01f, $"{s} m");
                last = at;
            }
        }

        [Test]
        public void Truck_HitsWhoStandsInTheLane_NotBesideIt_NorOnAnotherStorey()
        {
            Vector3 truck = new Vector3(0f, 4f, 0f), way = Vector3.right;
            Assert.IsTrue(TruckCourse.Hits(truck, way, new Vector3(4f, 5f, 1f), 4f));
            Assert.IsFalse(TruckCourse.Hits(truck, way, new Vector3(4f, 5f, 3.4f), 4f));
            Assert.IsFalse(TruckCourse.Hits(truck, way, new Vector3(-6f, 5f, 0f), 4f), "behind it");
            Assert.IsFalse(TruckCourse.Hits(truck, way, new Vector3(4f, 1f, 1f), 0f));
            // on the ramp: whoever stands where the ground is hit, above and below the middle
            QuarryPlan.Ramp ramp = QuarryPlan.Ramps[1];
            Vector3 middle = (ramp.From + ramp.To) * 0.5f, down = Vector3.left;
            Assert.IsTrue(TruckCourse.Hits(middle, down, middle + new Vector3(-4f, 0.1f, 0f), middle.y - 1f));
            Assert.IsTrue(TruckCourse.Hits(middle, down, middle + new Vector3(4f, 2.1f, 0f), middle.y + 1f));
        }

        // ---------- lunch break ----------

        [Test]
        public void Lunch_KeepsTheGuards_AndEmptiesTheRest()
        {
            Assert.IsTrue(LunchBreak.Stays(QuarryPlan.BossHome));
            foreach (var exit in QuarryLayout.Exits)
                Assert.IsTrue(LunchBreak.Stays(exit.Position), exit.Id);
            int gone = 0, all = 0;
            foreach (QuarryLayout.Squad squad in QuarryLayout.Squads)
            {
                if (squad.Boss)
                {
                    Assert.IsTrue(LunchBreak.Stays(squad.Position));
                    continue;
                }
                all++;
                gone += LunchBreak.Stays(squad.Position) ? 0 : 1;
            }
            Assert.Greater(gone, all / 2, "the way is free nearly everywhere");
        }

        // ---------- falcon hour ----------

        [Test]
        public void SomeCamp_IsAlwaysFarEnough()
        {
            for (float x = -80f; x <= 80f; x += 8f)
                for (float z = -80f; z <= 80f; z += 8f)
                    Assert.IsTrue(Array.Exists(QuarryLayout.FalconCamps, c => new Vector2(c.x - x, c.z - z).magnitude >= 40f), $"{x}, {z}");
        }
    }
}
