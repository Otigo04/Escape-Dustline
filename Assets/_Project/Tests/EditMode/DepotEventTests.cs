using System;
using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    // Which events a raid on Tungelheim Depot has and when, and what they are called.
    public class DepotEventTests
    {
        const float RaidSeconds = 1080f;

        [Test]
        public void TwoDifferentEvents_InTheirWindows()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedDepotEvent[] plan = DepotEventPlan.Roll(seed, RaidSeconds);
                Assert.AreEqual(2, plan.Length);
                Assert.AreNotEqual(plan[0].Kind, plan[1].Kind);
                Assert.That(plan[0].At, Is.InRange(DepotEventPlan.FirstFrom * RaidSeconds, DepotEventPlan.FirstTo * RaidSeconds));
                Assert.That(plan[1].At, Is.InRange(DepotEventPlan.LastFrom * RaidSeconds, DepotEventPlan.LastTo * RaidSeconds));
            }
        }

        [Test]
        public void SameSeed_SamePlan_AndEveryEventComesUp()
        {
            var seen = new HashSet<DepotEvent>();
            for (int seed = 0; seed < 100; seed++)
            {
                PlannedDepotEvent[] a = DepotEventPlan.Roll(seed, RaidSeconds), b = DepotEventPlan.Roll(seed, RaidSeconds);
                for (int i = 0; i < a.Length; i++)
                {
                    Assert.AreEqual(a[i].Kind, b[i].Kind);
                    Assert.AreEqual(a[i].At, b[i].At);
                    seen.Add(a[i].Kind);
                }
            }
            Assert.AreEqual(Enum.GetValues(typeof(DepotEvent)).Length, seen.Count);
        }

        [Test]
        public void Names_AreThoseOfTheDesign()
        {
            Assert.AreEqual("ARMORED TRAIN", DepotEventPlan.Banner(DepotEvent.ArmoredTrain));
            Assert.AreEqual("UNSCHEDULED ARRIVAL", DepotEventPlan.Banner(DepotEvent.UnscheduledArrival));
            Assert.AreEqual("DERAILMENT", DepotEventPlan.Banner(DepotEvent.Derailment));
            Assert.AreEqual("SIGNAL FAILURE", DepotEventPlan.Banner(DepotEvent.SignalFailure));
            Assert.AreEqual("MAIL RUN", DepotEventPlan.Banner(DepotEvent.MailRun));
            foreach (DepotEvent kind in Enum.GetValues(typeof(DepotEvent)))
                Assert.AreEqual(kind == DepotEvent.SignalFailure, DepotEventPlan.MapLabel(kind) == "", kind.ToString());
        }

        // The wagons fall between the freight track and the first siding and block neither.
        [Test]
        public void Wreck_StaysBetweenTheTracks()
        {
            Assert.Less(DepotWreck.Area.yMax, DepotPlan.FreightZ - DepotPlan.TrainWidth * 0.5f - 0.5f);
            Assert.Greater(DepotWreck.Area.yMin, DepotPlan.SidingZ[0] + DepotPlan.TrainWidth * 0.5f + 1f);
            Assert.IsFalse(DepotWreck.Area.Contains(new UnityEngine.Vector2(DepotWreck.Beside.x, DepotWreck.Beside.z)));
        }

        // Nothing solid of the map stands where the wagons come down.
        [Test]
        public void Wreck_HasRoom()
        {
            foreach (var prop in DepotLayout.Props)
                Assert.IsFalse(DepotWreck.Area.Contains(new UnityEngine.Vector2(prop.X, prop.Z)), $"{prop.Piece} at {prop.X}, {prop.Z}");
            foreach (var spot in DepotLayout.Containers)
                Assert.IsFalse(DepotWreck.Area.Contains(new UnityEngine.Vector2(spot.X, spot.Z)), $"{spot.Model} at {spot.X}, {spot.Z}");
        }
    }
}
