using System.Collections.Generic;
using System.IO;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The rules of blasts, ropeway, crusher, loose rocks and falcons in Kestrel Quarry, without a scene.
    public class QuarryMechanicsTests
    {
        const float Step = 1f / 30f;

        // ---------- blasts ----------

        [Test]
        public void Blasts_FollowTheirPlan_WithTheFullWarning_InEveryRaid()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var clock = new BlastClock(seed, 4);
                var seen = new HashSet<int>();
                for (int turn = 0; turn < 4; turn++)
                    Assert.IsTrue(seen.Add(clock.InTurn(turn)), $"seed {seed}");
                int opened = 0;
                for (float t = 0f; t < BlastClock.DueAt(3) + 30f; t += Step)
                {
                    int fired = clock.Tick(t, Step, false);
                    for (int i = 0; i < 4; i++)
                        if ((fired & 1 << i) != 0)
                        {
                            Assert.AreEqual(clock.InTurn(opened), i, $"seed {seed}");
                            Assert.AreEqual(BlastClock.DueAt(opened) + BlastClock.WarnSeconds, t, 0.2f, $"seed {seed}");
                            opened++;
                        }
                    Assert.AreEqual(opened, clock.Opened);
                }
                Assert.AreEqual(4, opened, $"seed {seed}");
            }
        }

        [Test]
        public void Box_FiresACharge_OnlyOnce_AndItsTurnIsLeftOut()
        {
            var clock = new BlastClock(3, 4);
            int first = clock.InTurn(0), second = clock.InTurn(1);
            Assert.IsTrue(clock.Light(first, BlastClock.BoxSeconds));
            Assert.IsFalse(clock.Light(first, BlastClock.BoxSeconds), "counts already");
            for (float t = 0f; t < BlastClock.BoxSeconds + 0.2f; t += Step)
                clock.Tick(t, Step, false);
            Assert.AreEqual(BlastState.Open, clock.State(first));
            Assert.IsFalse(clock.Light(first, 8f), "is gone");
            Assert.AreEqual(BlastClock.DueAt(1) - 20f, clock.NextIn(20f), 0.01f);
            // nothing happens when its turn would have been
            for (float t = 20f; t < BlastClock.DueAt(1) - 1f; t += Step)
                Assert.AreEqual(0, clock.Tick(t, Step, false));
            Assert.AreEqual(BlastState.Buried, clock.State(second));
        }

        [Test]
        public void PlannedCharge_WaitsForAnEvent_AndComesAfterwards()
        {
            var clock = new BlastClock(1, 4);
            for (float t = 0f; t < BlastClock.First + 40f; t += Step)
                Assert.AreEqual(0, clock.Tick(t, Step, true));
            Assert.AreEqual(-1, clock.Counting);
            clock.Tick(BlastClock.First + 40f, Step, false);
            Assert.AreEqual(clock.InTurn(0), clock.Counting);
        }

        [Test]
        public void Horn_SoundsThreeTimes()
        {
            Assert.AreEqual(1, BlastClock.HornsBy(15f, 15f));
            Assert.AreEqual(1, BlastClock.HornsBy(10.1f, 15f));
            Assert.AreEqual(2, BlastClock.HornsBy(9.9f, 15f));
            Assert.AreEqual(3, BlastClock.HornsBy(0.1f, 15f));
        }

        [Test]
        public void Blast_SparesTheStoreyItsWayDoesNotTouch()
        {
            QuarryLayout.BlastSite falcon = System.Array.Find(QuarryLayout.BlastSites, s => s.Id == QuarryLayout.FalconCut);
            bool At(float feet) => BlastClock.Reaches(falcon.Center, QuarryLayout.BlastRadius, falcon.LevelLow, falcon.LevelHigh, falcon.Center + Vector3.right * 2f, feet);
            Assert.IsFalse(At(0f), "pit");
            Assert.IsTrue(At(4f), "terrace");
            Assert.IsTrue(At(6f), "on the way itself");
            Assert.IsTrue(At(8f), "rim");
            Assert.IsFalse(BlastClock.Reaches(falcon.Center, QuarryLayout.BlastRadius, 1, 2, falcon.Center + Vector3.right * 9.5f, 4f));
        }

        [Test]
        public void EverySite_HasItsBox_OutsideTheRedZone()
        {
            foreach (QuarryLayout.BlastSite site in QuarryLayout.BlastSites)
            {
                QuarryLayout.BlastBoxSpot box = System.Array.Find(QuarryLayout.BlastBoxes, b => b.Site == site.Id);
                Assert.AreEqual(site.Id, box.Site);
                Vector3 d = box.Position - site.Center;
                d.y = 0f;
                Assert.Greater(d.magnitude, QuarryLayout.BlastRadius + BlastBox.HoldRadius, site.Id);
            }
        }

        [Test]
        public void TwoBlasts_OpenTheTrail_AndTheStormDoesToo()
        {
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.TwoBlasts, 0f, 900f, false, 0f, 1));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.TwoBlasts, 0f, 100f, false, 0f, 2));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.TwoBlasts, 0f, 1200f, true, 0f, 0));
            Assert.AreEqual("2 blasts to go", ExitRules.Status(ExitRule.TwoBlasts, 0f, 10f, false, 0f, 0));
            Assert.AreEqual("1 blast to go", ExitRules.Status(ExitRule.TwoBlasts, 0f, 10f, false, 0f, 1));
        }

        // ---------- ropeway ----------

        [Test]
        public void Bucket_GoesRoundWithoutAJump_AndEndsWhereItBegan()
        {
            RopewayLoop.At(0f, out Vector3 last, out _, out _);
            Assert.Less((last - QuarryPlan.Ropeway[0]).magnitude, 0.05f);
            bool below = false;
            for (float t = Step; t <= RopewayLoop.Round * 2f; t += Step)
            {
                BucketPhase phase = RopewayLoop.At(t, out Vector3 at, out _, out _);
                Assert.Less((at - last).magnitude, 14f * Step, $"{phase} at {t}");
                below |= phase == BucketPhase.Unloading && (at - QuarryPlan.Ropeway[QuarryPlan.Ropeway.Length - 1]).magnitude < 0.05f;
                last = at;
            }
            Assert.IsTrue(below, "it stops at the end");
        }

        [Test]
        public void ABucketStandsAtTheTop_EveryNineSeconds_AndNeverTwo()
        {
            for (float t = 0f; t < RopewayLoop.Round; t += Step)
            {
                int docked = 0;
                for (int i = 0; i < RopewayLoop.Buckets; i++)
                    if (RopewayLoop.At(t + i * RopewayLoop.Every, out _, out _, out _) == BucketPhase.Docked)
                        docked++;
                Assert.AreEqual(Mathf.Repeat(t, RopewayLoop.Every) < RopewayLoop.DockSeconds - 0.01f ? 1 : 0, docked, 0.01f + (Mathf.Abs(Mathf.Repeat(t, RopewayLoop.Every) - RopewayLoop.DockSeconds) < 0.05f ? 1f : 0f), $"at {t}");
            }
        }

        [Test]
        public void Bucket_NeverRunsThroughTheGround()
        {
            for (float s = 0f; s <= RopewayCourse.Length; s += 0.25f)
            {
                Vector3 p = RopewayCourse.Point(s);
                Assert.Greater(p.y, QuarryPlan.GroundAt(p.x, p.z) - 0.05f, $"{s} m");
            }
        }

        [Test]
        public void NobodyBoardsABucketOnItsWay()
        {
            Assert.IsTrue(RopewayLoop.CanBoard(BucketPhase.Docked, 0f));
            Assert.IsFalse(RopewayLoop.CanBoard(BucketPhase.Down, 5f));
            Assert.IsFalse(RopewayLoop.CanBoard(BucketPhase.Up, 0f));
            Assert.IsFalse(RopewayLoop.CanBoard(BucketPhase.Unloading, RopewayCourse.Length));
        }

        // ---------- crusher ----------

        [Test]
        public void Crusher_Warns_Runs_Rests_AndTakesNoSecondPull()
        {
            var clock = new CrusherClock();
            Assert.IsFalse(clock.Tick(10f), "nobody pulled");
            Assert.IsTrue(clock.Pull());
            Assert.IsFalse(clock.Pull());
            float ran = 0f, t = 0f;
            int blows = 0;
            while (clock.Phase != CrusherPhase.Rest && t < 100f)
            {
                bool blow = clock.Tick(Step);
                Assert.IsTrue(!blow || clock.Runs, "bites only while it runs");
                blows += blow ? 1 : 0;
                ran += clock.Runs ? Step : 0f;
                if (clock.Phase == CrusherPhase.Pause)
                    Assert.IsFalse(clock.Pull(), "pause");
                t += Step;
            }
            Assert.AreEqual(CrusherClock.RunSeconds, ran, 0.1f);
            Assert.AreEqual(CrusherClock.WarnSeconds + CrusherClock.RunSeconds + CrusherClock.PauseSeconds, t, 0.2f);
            Assert.AreEqual(CrusherClock.RunSeconds / CrusherClock.BlowEvery, blows, 1.1f);
            Assert.IsTrue(clock.Pull(), "and again");
        }

        // The quest place "k_jaws": x 53 to 60, z -58.5 to -53.5
        [Test]
        public void Jaws_LieInTheQuestPlace_AndTheBeltLeadsThere()
        {
            for (float x = 20f; x < 70f; x += 0.1f)
                for (float z = -60f; z < -52f; z += 0.25f)
                    if (CrusherClock.InJaws(new Vector3(x, 0f, z), 0.3f))
                        Assert.IsTrue(x >= 53f && x <= 60f && z >= -58.5f && z <= -53.5f, $"{x}, {z}");
            // carried from the first meter, somebody on the belt gets a bite before he is past the jaws
            float at = QuarryPlan.BeltFrom.x + 0.1f;
            while (CrusherClock.OnBelt(new Vector3(at, 0f, QuarryPlan.BeltFrom.z), 0.3f) && !CrusherClock.InJaws(new Vector3(at, 0f, QuarryPlan.BeltFrom.z), 0.3f))
                at += CrusherClock.BeltSpeed * Step;
            Assert.IsTrue(CrusherClock.InJaws(new Vector3(at, 0f, QuarryPlan.BeltFrom.z), 0.3f));
            Assert.IsFalse(CrusherClock.OnBelt(QuarryLayout.CrusherLever, 0f));
            Assert.IsFalse(CrusherClock.OnBelt(QuarryLayout.CrusherThrow, 0f), "the player lands beside the belt");
            Assert.IsFalse(CrusherClock.OnBelt(new Vector3(45f, 0f, QuarryPlan.BeltFrom.z), 4f), "another storey");
        }

        // ---------- loose rocks ----------

        [Test]
        public void Rock_FallsAStorey_AndHurtsOnlyDownThere()
        {
            foreach (QuarryLayout.LooseRockSpot spot in QuarryLayout.LooseRocks)
            {
                var roll = new RockRoll(spot.Position, spot.Impact, spot.Landing);
                Assert.AreEqual(spot.Position, roll.At(0f));
                Assert.Less((roll.At(RockRoll.Seconds) - spot.Landing).magnitude, 0.01f);
                Assert.AreEqual(4f, spot.Position.y - spot.Landing.y, 0.01f, "one storey");
                Assert.IsFalse(RockRoll.Hurts(RockRoll.TipSeconds), "the lane is red first");
                Vector3 last = roll.At(0f);
                for (float t = 0f; t <= RockRoll.Seconds; t += Step)
                {
                    Vector3 at = roll.At(t);
                    Assert.Less((at - last).magnitude, 1f, $"{t}");
                    if (RockRoll.Hurts(t))
                        Assert.Less(at.y - spot.Landing.y, 2.2f, $"{t}");
                    last = at;
                }
            }
        }

        // ---------- falcons ----------

        [Test]
        public void Falcons_NeverShareAPerch_NorJump()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var mind = new KestrelMind(seed, Kestrels.Birds, QuarryLayout.Perches);
                var last = new Vector3[mind.Count];
                for (int i = 0; i < last.Length; i++)
                    last[i] = mind[i].At;
                float now = 0f;
                for (int n = 0; n < 1800; n++, now += Step)
                {
                    // somebody runs by below one of them now and then
                    if (n % 300 == 0)
                        mind.Scare(mind[n / 300 % mind.Count].At, now);
                    mind.Tick(now, Step, Vector3.zero);
                    var taken = new HashSet<int>();
                    for (int i = 0; i < mind.Count; i++)
                    {
                        Assert.Less((mind[i].At - last[i]).magnitude, KestrelMind.FlySpeed * Step + 0.01f, $"seed {seed} bird {i}");
                        Assert.IsTrue(mind[i].Perch < 0 || taken.Add(mind[i].Perch), $"seed {seed} bird {i}");
                        last[i] = mind[i].At;
                    }
                }
            }
        }

        [Test]
        public void Falcon_RisesFromARunnerBelow_NotFromOneFarAway_AndSitsDownAgain()
        {
            var mind = new KestrelMind(5, 1, QuarryLayout.Perches);
            Vector3 perch = mind[0].At;
            Assert.AreEqual(-1, mind.Scare(perch + Vector3.right * 11f, 0f));
            Assert.AreEqual(0, mind.Scare(perch + new Vector3(4f, -4f, 0f), 0f));
            Assert.AreEqual(KestrelMind.Mood.Circles, mind[0].Mood);
            for (float now = 0f; now < 60f; now += Step)
                mind.Tick(now, Step, perch);
            Assert.AreEqual(KestrelMind.Mood.Sits, mind[0].Mood);
        }

        [Test]
        public void GuardingFalcon_StaysOverTheCache_UntilItIsOpen_AndGathersForTheHour()
        {
            var mind = new KestrelMind(9, Kestrels.Birds, QuarryLayout.Perches);
            Vector3 cache = QuarryLayout.FalconCaches[0], camp = QuarryLayout.FalconCamps[0];
            mind.Guard(cache, QuarryLayout.FalconCircleRadius, QuarryLayout.FalconCircleHeight);
            float now = 0f;
            void Run(float seconds)
            {
                for (float end = now + seconds; now < end; now += Step)
                    mind.Tick(now, Step, Vector3.zero);
            }
            float Far(int i, Vector3 to) => new Vector2(mind[i].At.x - to.x, mind[i].At.z - to.z).magnitude;
            Run(60f);
            Assert.AreEqual(QuarryLayout.FalconCircleRadius, Far(0, cache), 1f);
            mind.Gather(camp, 7.5f, 9.5f);
            Run(60f);
            for (int i = 0; i < mind.Count; i++)
                Assert.Less(Far(i, camp), 9f, $"bird {i}");
            mind.Scatter(now);
            Run(60f);
            Assert.AreEqual(QuarryLayout.FalconCircleRadius, Far(0, cache), 1f, "back at its crate");
            mind.Unguard();
            Run(60f);
            Assert.AreEqual(KestrelMind.Mood.Sits, mind[0].Mood);
        }

        [Test]
        public void FalconCache_LiesAtOneOfItsSixPlaces_AndEveryPlaceComesUp()
        {
            var seen = new HashSet<Vector3>();
            for (int seed = 0; seed < 300; seed++)
            {
                Assert.Contains(Kestrels.CacheOf(seed), QuarryLayout.FalconCaches);
                Assert.AreEqual(Kestrels.CacheOf(seed), Kestrels.CacheOf(seed));
                seen.Add(Kestrels.CacheOf(seed));
            }
            Assert.AreEqual(QuarryLayout.FalconCaches.Length, seen.Count);
        }

        // ---------- the rest ----------

        [Test]
        public void EverySound_IsOnTheList()
        {
            string list = File.ReadAllText(Path.Combine(Application.dataPath, "..", "Icon Dump", "Anforderungen", "SOUND-LISTE.md"));
            foreach (string id in QuarrySounds.All)
                StringAssert.Contains("`" + id + "`", list);
        }

        [Test]
        public void Elsewhere_NothingOfTheQuarryExists()
        {
            Assert.IsNull(QuarryDirector.Current);
            Assert.IsNull(QuarryBlasts.Current);
        }
    }
}
