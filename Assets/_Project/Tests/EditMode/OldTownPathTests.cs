using Dustline.Combat;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The ways of Old Tungelheim: who sets off, how he flies, where he comes down, and what stays apart from what.
    public class OldTownPathTests
    {
        const float Railing = 0.9f;
        static readonly Vector3 From = new Vector3(0f, 8f, 0f), To = new Vector3(6.4f, 8f, 0f);

        [SetUp]
        [TearDown]
        public void Quiet() => NoiseBus.Clear();

        static bool Wants(Vector3 feet, Vector3 move) => OldTownPathsMath.Wants(feet, move, From, To, 1.1f);

        // ---------- who sets off ----------

        [Test]
        public void AtTheEdge_RunningAcross_SetsOff() => Assert.IsTrue(Wants(From, Vector3.right));

        [Test]
        public void StandingOrRunningAlongOrBack_StaysOnTheRoof()
        {
            Assert.IsFalse(Wants(From, Vector3.zero));
            Assert.IsFalse(Wants(From, Vector3.forward));
            Assert.IsFalse(Wants(From, Vector3.left));
        }

        [Test]
        public void FarFromTheMarkOrOnAnotherStorey_NobodySetsOff()
        {
            Assert.IsFalse(Wants(From + Vector3.left * 2f, Vector3.right));
            Assert.IsFalse(Wants(From + Vector3.forward * 1.5f, Vector3.right));
            Assert.IsFalse(Wants(From + Vector3.down * 4f, Vector3.right));
        }

        [Test]
        public void Latch_KeepsShutUntilTheStickIsLetGo()
        {
            var latch = new WayLatch();
            Assert.IsFalse(latch.Tick(0.1f, true, 0.15f));
            Assert.IsTrue(latch.Tick(0.1f, true, 0.15f));
            latch.Shut();
            for (int i = 0; i < 50; i++)
                Assert.IsFalse(latch.Tick(0.1f, true, 0.15f));
            Assert.IsFalse(latch.Tick(0.1f, false, 0.15f));
            Assert.IsTrue(latch.Tick(0.2f, true, 0.15f));
        }

        // ---------- the arcs ----------

        [Test]
        public void EveryJump_StartsAndEndsAtItsMarks_AndClearsBothRailings()
        {
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
            {
                if (link.Kind != OldTownPlan.LinkKind.Jump)
                    continue;
                Assert.Less((OldTownPathsMath.Jump(link.From, link.To, 0f) - link.From).magnitude, 0.001f, link.Id);
                Assert.Less((OldTownPathsMath.Jump(link.From, link.To, 1f) - link.To).magnitude, 0.001f, link.Id);
                float length = (link.To - link.From).magnitude, edge = OldTownPathsMath.ToEdge / length;
                for (float u = 0f; u <= 1f; u += 0.02f)
                    Assert.GreaterOrEqual(OldTownPathsMath.Jump(link.From, link.To, u).y, OldTownPlan.RoofLevel - 0.001f, link.Id);
                Assert.Greater(OldTownPathsMath.Jump(link.From, link.To, edge).y, OldTownPlan.RoofLevel + Railing, link.Id);
                Assert.Greater(OldTownPathsMath.Jump(link.From, link.To, 1f - edge).y, OldTownPlan.RoofLevel + Railing, link.Id);
            }
        }

        [Test]
        public void EveryLandingSpot_LiesBehindTheEdge()
        {
            Vector3 way = OldTownPathsMath.Way(From, To);
            for (int i = 0; i < OldTownPathsMath.Spots; i++)
                foreach (float aside in new[] { -1.1f, 0f, 1.1f })
                {
                    Vector3 spot = OldTownPathsMath.Spot(i, aside, way, To);
                    Assert.GreaterOrEqual(Vector3.Dot(spot - To, way), -0.001f);
                    Assert.AreEqual(To.y, spot.y, 0.001f);
                }
        }

        [Test]
        public void EveryAwning_IsReachedOverTheRailing_AndLeadsDownToTheStreet()
        {
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
            {
                if (link.Kind != OldTownPlan.LinkKind.Awning)
                    continue;
                Vector3 cloth = OldTownPathsMath.AwningOf(link.From, link.To), way = OldTownPathsMath.Way(link.From, link.To);
                Assert.Less((OldTownPathsMath.Drop(link.From, cloth, link.To, 0f) - link.From).magnitude, 0.001f);
                Assert.Less((OldTownPathsMath.Drop(link.From, cloth, link.To, 1f) - link.To).magnitude, 0.001f);
                Assert.Less((OldTownPathsMath.Drop(link.From, cloth, link.To, OldTownPathsMath.BounceAt) - cloth).magnitude, 0.01f);
                for (float u = 0f; u <= 1f; u += 0.01f)
                {
                    Vector3 at = OldTownPathsMath.Drop(link.From, cloth, link.To, u);
                    float along = Vector3.Dot(at - link.From, way);
                    // over the roof until he is past the railing
                    if (along < OldTownPathsMath.ToEdge + 0.1f)
                        Assert.GreaterOrEqual(at.y, OldTownPlan.RoofLevel - 0.001f, link.Id);
                    if (Mathf.Abs(along - OldTownPathsMath.ToEdge) < 0.1f)
                        Assert.Greater(at.y, OldTownPlan.RoofLevel + Railing, link.Id);
                    Assert.GreaterOrEqual(at.y, -0.001f, link.Id);
                }
            }
        }

        [Test]
        public void EveryZipline_RunsFromEndToEnd_OverTheRailing_AndAlwaysForward()
        {
            foreach (OldTownPlan.Link link in OldTownPlan.Links)
            {
                if (link.Kind != OldTownPlan.LinkKind.Zipline)
                    continue;
                var motion = new ZipMotion(link.From, link.To);
                Assert.AreEqual(0f, motion.Along(0f), 0.001f);
                Assert.AreEqual(motion.Length, motion.Along(motion.Seconds), 0.01f);
                Assert.Less((motion.Feet(0f) - link.From).magnitude, 0.01f, link.Id);
                Assert.Less((motion.Feet(motion.Length) - link.To).magnitude, 0.01f, link.Id);
                float before = -0.001f;
                for (float t = 0f; t <= motion.Seconds; t += 0.05f)
                {
                    float along = motion.Along(t);
                    Assert.GreaterOrEqual(along, before, link.Id);
                    Assert.LessOrEqual(along - before, ZipMotion.Speed * 0.05f + 0.01f, link.Id);
                    before = along;
                    Assert.GreaterOrEqual(motion.Feet(along).y, -0.01f, link.Id);
                }
                // wherever he crosses the edge of a house on the roof level
                bool crossed = false;
                for (float along = 0f; along < motion.Length; along += 0.05f)
                {
                    Vector3 here = motion.Feet(along), next = motion.Feet(along + 0.05f);
                    if (OldTownPlan.HouseAt(here.x, here.z)?.Id == OldTownPlan.HouseAt(next.x, next.z)?.Id)
                        continue;
                    crossed = true;
                    Assert.Greater(here.y, OldTownPlan.RoofLevel + Railing, $"{link.Id} at {here}");
                }
                Assert.IsTrue(crossed, link.Id);
            }
        }

        // ---------- the tunnel ----------

        [Test]
        public void Mark_InTheOtherWorld_IsShownAtTheNearestStairOrNotAtAll()
        {
            OldTownPlan.TunnelStair market = OldTownPlan.Stairs[1];
            Vector3 town = market.Town + Vector3.forward * 5f, below = market.Below;
            Assert.IsTrue(OldTownPathsMath.Mark(town, market.Town, false, out Vector3 at));
            Assert.AreEqual(town, at);
            Assert.IsFalse(OldTownPathsMath.Mark(town, below, false, out _));
            Assert.IsTrue(OldTownPathsMath.Mark(town, below, true, out at));
            Assert.AreEqual(market.Below, at);
            Assert.IsTrue(OldTownPathsMath.Mark(below, town, true, out at));
            Assert.AreEqual(market.Town, at);
        }

        [Test]
        public void Noise_DoesNotCrossBetweenTownAndTunnel()
        {
            Vector3 town = new Vector3(0f, 0f, -98f), tunnel = new Vector3(0f, 0f, -104f);
            NoiseBus.Split(-OldTownPlan.Half - 20f);
            NoiseBus.Emit(town, 50f, 10f);
            Assert.IsFalse(NoiseBus.Heard(tunnel, 9f, out _));
            Assert.IsTrue(NoiseBus.Heard(town + Vector3.forward * 5f, 9f, out _));
            NoiseBus.Clear();
            NoiseBus.Emit(town, 50f, 10f);
            Assert.IsTrue(NoiseBus.Heard(tunnel, 9f, out _), "other maps have no such line");
        }

        [Test]
        public void GhostTram_WarnsBeforeEveryRun_AndComesAgain()
        {
            Assert.AreEqual(TramPhase.Quiet, GhostTramTimes.At(0f, out _, out _));
            for (int i = 0; i < 4; i++)
            {
                float start = GhostTramTimes.First + i * GhostTramTimes.Every;
                Assert.AreEqual(TramPhase.Quiet, GhostTramTimes.At(start - GhostTramTimes.Warn - 0.5f, out _, out _));
                Assert.AreEqual(TramPhase.Warning, GhostTramTimes.At(start - 1f, out _, out float left));
                Assert.AreEqual(1f, left, 0.01f);
                Assert.AreEqual(TramPhase.Running, GhostTramTimes.At(start + 1f, out float nose, out _));
                Assert.AreEqual(GhostTramTimes.FromX + GhostTramTimes.Speed, nose, 0.05f);
            }
        }

        [Test]
        public void GhostTram_HitsOnlyTheTrack_AndNeverTheExit()
        {
            float z = OldTownPlan.TunnelTrackZ;
            Assert.IsTrue(GhostTramTimes.Hits(0f, 0f, z));
            Assert.IsFalse(GhostTramTimes.Hits(0f, 3f, z));
            Assert.IsFalse(GhostTramTimes.Hits(0f, -8f, z));
            Assert.IsFalse(GhostTramTimes.Hits(0f, 0f, z + OldTownPlan.TunnelTrackWidth * 0.5f));
            foreach (OldTownPlan.TunnelStair stair in OldTownPlan.Stairs)
                Assert.IsFalse(GhostTramTimes.Hits(stair.Below.x, stair.Below.x, stair.Below.z), stair.Id);
            foreach (var exit in OldTownLayout.Exits)
                if (OldTownPlan.InTunnel(exit.Position))
                    Assert.Greater(exit.Position.x - 2.5f, GhostTramTimes.UntilX);
        }

        // ---------- elsewhere ----------

        [Test]
        public void WithoutTheMap_NothingIsThere()
        {
            Assert.IsNull(OldTownPaths.Current);
            Assert.IsNull(TownClock.Current);
            Assert.IsFalse(OldTownPaths.Travelling);
        }
    }
}
