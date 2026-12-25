using System;
using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The four events of Hollow Mine and its lift: when they come and what they promise. No scene needed.
    public class MineEventTests
    {
        const float Step = 1f / 30f;
        // the player on foot, and the time he needs to see it
        const float Walk = 3.12f, React = 0.6f;

        static MineEvent[] Kinds => (MineEvent[])Enum.GetValues(typeof(MineEvent));

        [TearDown]
        public void TearDown() => MineGloom.Reset();

        // ---------- the plan ----------

        [Test]
        public void Plan_HasTwoOrThreeDifferentEvents_InTheirWindows_TheSameForASeed()
        {
            var seen = new HashSet<MineEvent>();
            var counts = new HashSet<int>();
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedMineEvent[] plan = MineEventPlan.Roll(seed, 1200f);
                CollectionAssert.AreEqual(plan, MineEventPlan.Roll(seed, 1200f), $"seed {seed}");
                Assert.That(plan.Length, Is.InRange(MineEventPlan.Fewest, MineEventPlan.Most));
                Assert.AreEqual(plan.Length, plan.Select(p => p.Kind).Distinct().Count(), $"seed {seed}");
                counts.Add(plan.Length);
                for (int i = 0; i < plan.Length; i++)
                {
                    Assert.That(plan[i].At, Is.InRange(MineEventPlan.From[i] * 1200f - 0.01f, MineEventPlan.To[i] * 1200f + 0.01f), $"seed {seed}");
                    seen.Add(plan[i].Kind);
                }
            }
            Assert.AreEqual(Kinds.Length, seen.Count);
            Assert.AreEqual(2, counts.Count, "two and three both come up");
        }

        [Test]
        public void EveryEvent_HasItsOwnWords()
        {
            Assert.AreEqual(Kinds.Length, Kinds.Select(MineEventPlan.Banner).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(MineEventPlan.MapLabel).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(k => MineDirector.Words(k, 5)).Distinct().Count());
            Assert.IsEmpty(MineEventPlan.MapLabel(MineEvent.LampsOut), "it is everywhere");
        }

        // ---------- cave-in ----------

        [Test]
        public void CaveSpots_AreEnough_Open_AndNeverAtAnExit_InTheArena_OrOnTheRails()
        {
            Assert.GreaterOrEqual(CaveSpots.All.Count, 6);
            Assert.GreaterOrEqual(CaveSpots.All.Select(s => s.Tunnel).Distinct().Count(), 4, "all over the map");
            // the lift, and the walls the other two exits stand at (contract)
            var exits = new[] { MinePlan.Lift, new Vector3(64f, 0f, -48f), new Vector3(-64f, 0f, 0f) };
            foreach (CaveSpots.Spot spot in CaveSpots.All)
                foreach (Vector3 at in spot.Circles.Append(spot.Crate))
                {
                    string where = $"{spot.Tunnel} {at}";
                    Assert.IsTrue(MinePlan.IsOpen(at.x, at.z, 0.7f), where);
                    Assert.Greater(MineModels.Flat(at, MinePlan.BossHome), MinePlan.ArenaRadius + CaveSpots.Radius, where);
                    Assert.Greater(GhostCourse.Beside(at.x, at.z), GhostCourse.HalfWidth + GhostCourse.Reach + 0.5f, where);
                    foreach (Vector3 exit in exits)
                        Assert.Greater(MineModels.Flat(at, exit), 7f, where);
                }
        }

        [Test]
        public void CaveIn_LeavesTimeToWalkOut_FromEveryCircle()
        {
            const float Far = (CaveSpots.WarnSeconds - React) * Walk;
            foreach (CaveSpots.Spot spot in CaveSpots.All)
                foreach (Vector3 from in spot.Circles)
                {
                    bool Escape(float angle)
                    {
                        for (float d = 0.2f; d < Far; d += 0.2f)
                        {
                            Vector3 p = from + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * d;
                            if (!MinePlan.IsOpen(p.x, p.z, 0.4f))
                                return false;
                            if (spot.Circles.All(c => MineModels.Flat(c, p) > CaveSpots.Radius + 0.4f))
                                return true;
                        }
                        return false;
                    }
                    Assert.IsTrue(Enumerable.Range(0, 48).Any(i => Escape(i * Mathf.PI / 24f)), $"{spot.Tunnel} {from}");
                }
        }

        [Test]
        public void CaveIn_LeavesTheTunnelOpen_BesideItsCrate()
        {
            foreach (CaveSpots.Spot spot in CaveSpots.All)
            {
                Assert.LessOrEqual(MinePlan.Depth(spot.Seam.x, spot.Seam.z), 0.35f, $"{spot.Tunnel}: ore is in the wall");
                // from the edge of the crate to the other wall
                float free = 0f;
                for (float d = 0.7f; d < 9f && MinePlan.Depth(spot.Crate.x + spot.Out.x * d, spot.Crate.z + spot.Out.z * d) > 0f; d += 0.1f)
                    free += 0.1f;
                Assert.Greater(free, 2f, spot.Tunnel);
            }
        }

        // ---------- the ghost train ----------

        [Test]
        public void Train_StaysInOpenGround_WithoutAJump()
        {
            Vector3 last = GhostCourse.Point(0f);
            for (float s = 0f; s <= GhostCourse.Length; s += 0.25f)
            {
                Vector3 at = GhostCourse.Point(s);
                Assert.IsTrue(MinePlan.IsOpen(at.x, at.z, GhostCourse.HalfWidth + 0.8f), $"{s} m: room beside it");
                Assert.Less((at - last).magnitude, 0.3f, $"{s} m");
                Assert.AreEqual(1f, GhostCourse.Way(s).magnitude, 0.01f, $"{s} m");
                Assert.Less(GhostCourse.Beside(at.x, at.z), 1f, $"{s} m: on the rails of the plan");
                last = at;
            }
        }

        [Test]
        public void Train_WarnsThreeSecondsBefore_EverywhereOnTheTrack()
        {
            // the loco itself stands on the first meters while it warns
            for (float s = GhostCourse.LocoHalf; s <= GhostCourse.Length; s += 0.5f)
                Assert.GreaterOrEqual(GhostCourse.WarningAt(s), 3f, $"{s} m");
            // enough to step off the track, twice over
            Assert.Greater((3f - React) * Walk, 2f * (GhostCourse.HalfWidth + GhostCourse.Reach));
        }

        [Test]
        public void Train_HitsWhoIsOnTheTrack_NotBesideIt()
        {
            Vector3 way = Vector3.right;
            Assert.IsTrue(GhostCourse.Hits(Vector3.zero, way, GhostCourse.LocoHalf, new Vector3(1.6f, 1.1f, 0.9f)));
            Assert.IsFalse(GhostCourse.Hits(Vector3.zero, way, GhostCourse.LocoHalf, new Vector3(0f, 1.1f, 1.2f)));
            Assert.IsFalse(GhostCourse.Hits(Vector3.zero, way, GhostCourse.LocoHalf, new Vector3(2.2f, 1.1f, 0f)));
            // the cars hang together, nobody stands unhurt between two of them
            for (int i = 1; i < GhostCourse.Cars; i++)
                Assert.Less(GhostCourse.Offset(i - 1) - GhostCourse.Offset(i) - GhostCourse.HalfOf(i - 1) - GhostCourse.HalfOf(i), 2f * GhostCourse.Reach);
        }

        [Test]
        public void Train_LosesItsCrate_BesideTheTrack_InTheOpen()
        {
            Vector3 at = GhostCourse.Drop();
            Assert.IsTrue(MinePlan.IsOpen(at.x, at.z, 1f));
            Assert.Greater(GhostCourse.Beside(at.x, at.z), GhostCourse.HalfWidth + 0.8f);
            Assert.Greater(MineModels.Flat(at, MinePlan.Lift), 8f, "not in the exit");
            Assert.IsTrue(MinePlan.IsOpen(GhostTrain.Stand.x, GhostTrain.Stand.z, 1f));
            Assert.Greater(GhostCourse.Beside(GhostTrain.Stand.x, GhostTrain.Stand.z), 3f);
        }

        // ---------- crystals ----------

        [Test]
        public void RareCrystal_HasItsPlacesInTheGrotto()
        {
            foreach (Vector3 at in CrystalSong.Places)
            {
                Assert.IsTrue(CrystalSong.InGrotto(at), at.ToString());
                Assert.IsTrue(MinePlan.IsOpen(at.x, at.z, 3f), at.ToString());
            }
            Assert.IsFalse(CrystalSong.InGrotto(MinePlan.Lift));
            Assert.AreEqual(0f, CrystalSong.Bright(0f));
            Assert.AreEqual(1f, CrystalSong.Bright(CrystalSong.Seconds * 0.5f));
            Assert.AreEqual(0f, CrystalSong.Bright(CrystalSong.Seconds));
        }

        // ---------- lamps ----------

        [Test]
        public void LampsOut_IsDark_AndTheLightAlwaysComesBack()
        {
            Assert.AreEqual(0f, LampsOut.Amount(-1f));
            Assert.AreEqual(LampsOut.Dark, LampsOut.Amount(LampsOut.Seconds * 0.5f));
            Assert.AreEqual(0f, LampsOut.Amount(LampsOut.Seconds));

            var lamps = new LampsOut();
            lamps.Begin();
            for (float t = 0f; t < LampsOut.Seconds + 1f; t += Step)
                lamps.Tick(Step);
            Assert.IsFalse(lamps.Running);
            Assert.AreEqual(0f, MineGloom.Wanted);

            // the raid ends in the middle of it
            lamps.Begin();
            for (float t = 0f; t < 10f; t += Step)
                lamps.Tick(Step);
            Assert.AreEqual(LampsOut.Dark, MineGloom.Wanted, 0.001f);
            lamps.Stop();
            Assert.AreEqual(0f, MineGloom.Wanted);
        }

        [Test]
        public void LampsOut_LeavesTheDarkOfTheBoss()
        {
            MineGloom.Ask("boss", 0.6f);
            var lamps = new LampsOut();
            lamps.Begin();
            lamps.Stop();
            Assert.AreEqual(0.6f, MineGloom.Wanted, 0.001f);
        }

        // ---------- lift and content ----------

        [Test]
        public void Cage_IsDownAtFirst_AndUpAtTheEnd()
        {
            Assert.AreEqual(0f, MineLift.Height(0f));
            Assert.AreEqual(1f, MineLift.Height(1f));
        }

        [Test]
        public void EverySound_IsThere()
        {
            var library = Resources.Load<Dustline.Audio.SoundLibrary>(Dustline.Audio.SoundLibrary.ResourcePath);
            Assert.IsNotNull(library);
            foreach (string id in MineSounds.All)
                Assert.IsNotNull(library.Find(id), id);
        }

        [Test]
        public void Content_KnowsItsNames()
        {
            Assert.AreEqual(MineContent.Needed.Length, MineContent.Needed.Distinct().Count());
            foreach (string model in MineContent.Needed)
                StringAssert.StartsWith("Mine_", model);
        }
    }
}
