using System.Collections.Generic;
using System.Linq;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The six events of Checkpoint Zero, its exit with a visa, its shelter from the storm and its map, without a scene.
    public class CheckpointEventTests
    {
        const float Step = 1f / 30f;
        const float Duration = 24f * 60f;
        const int Seeds = 200;

        static readonly CheckpointEvent[] Kinds = (CheckpointEvent[])System.Enum.GetValues(typeof(CheckpointEvent));

        // ---------- the plan ----------

        [Test]
        public void Plan_ThreeDifferentOnes_InTheirWindows_SameSeedSamePlan()
        {
            var seen = new HashSet<CheckpointEvent>();
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedCheckpointEvent[] plan = CheckpointEventPlan.Roll(seed, Duration);
                CollectionAssert.AreEqual(plan, CheckpointEventPlan.Roll(seed, Duration));
                Assert.AreEqual(3, plan.Length);
                Assert.AreEqual(3, plan.Select(p => p.Kind).Distinct().Count(), $"seed {seed}");
                for (int i = 0; i < plan.Length; i++)
                    Assert.That(plan[i].At / Duration, Is.InRange(CheckpointEventPlan.Windows[i].x, CheckpointEventPlan.Windows[i].y));
                seen.UnionWith(plan.Select(p => p.Kind));
            }
            CollectionAssert.AreEquivalent(Kinds, seen);
        }

        [Test]
        public void EveryEvent_HasItsWordsAndItsPlace()
        {
            Assert.AreEqual(Kinds.Length, Kinds.Select(CheckpointEventPlan.Banner).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(CheckpointEventPlan.MapLabel).Distinct().Count());
            foreach (CheckpointEvent kind in Kinds)
                Assert.AreEqual(CheckpointEventPlan.SpotOf(kind), CheckpointLayout.FindEvent(CheckpointEventPlan.SpotOf(kind)).Id, kind.ToString());
        }

        static float Longest
        {
            get
            {
                float tank = TankRide.WarnSeconds + TankRide.PushSeconds;
                for (float s = 0f; s < TankRide.Course.Length - 0.05f && tank < 600f; tank += Step)
                    s = TankRide.Next(s, TankRide.Course.Length, Step);
                return Mathf.Max(tank, BalloonFlight.Seconds, BorderOpen.Seconds, LuggageThrows.Seconds, FireworkShow.Seconds, LightningPlan.Seconds);
            }
        }

        [Test]
        public void BetweenTwoEvents_ItIsCalm_AndTheLastOneIsOverBeforeTheStorm()
        {
            for (int i = 1; i < CheckpointEventPlan.PerRaid; i++)
                Assert.Greater((CheckpointEventPlan.Windows[i].x - CheckpointEventPlan.Windows[i - 1].y) * Duration, Longest + CheckpointAgenda.Calm);
            Assert.Less(CheckpointEventPlan.Windows[2].y * Duration + Longest, Duration - CheckpointAgenda.LastStart);
            Assert.Less(Longest, CheckpointAgenda.LastStart, "one that starts last is still done before the last call");
        }

        [Test]
        public void Agenda_NeverStartsTwo_AndWaitsForThePlayer()
        {
            PlannedCheckpointEvent[] plan = CheckpointEventPlan.Roll(7, Duration);
            var agenda = new CheckpointAgenda(plan, Duration);
            Assert.AreEqual(-1, agenda.Next(plan[0].At - 1f, false), "too early");
            Assert.AreEqual(-1, agenda.Next(plan[0].At, true), "busy");
            Assert.AreEqual(0, agenda.Next(plan[0].At, false));
            agenda.Failed(0, plan[0].At);
            Assert.AreEqual(-1, agenda.Next(plan[0].At + CheckpointAgenda.TryAgain - 1f, false));
            Assert.AreEqual(0, agenda.Next(plan[0].At + CheckpointAgenda.TryAgain, false));
            agenda.Started(0);
            // the clock was turned ahead: the second is due the moment the first ends, and still waits
            float now = plan[1].At;
            agenda.Ended(now);
            Assert.AreEqual(-1, agenda.Next(now + CheckpointAgenda.Calm - 1f, false));
            Assert.AreEqual(1, agenda.Next(now + CheckpointAgenda.Calm, false));
            agenda.Started(1);
            agenda.Hold(plan[2].At, 6f);
            Assert.AreEqual(-1, agenda.Next(plan[2].At + 5f, false), "just stepped off");
            Assert.AreEqual(-1, agenda.Next(Duration - CheckpointAgenda.LastStart + 1f, false), "too late");
        }

        // ---------- the tank ----------

        [Test]
        public void Tank_RollsWithoutAJump_AndStopsAtTheEnd()
        {
            float length = TankRide.Course.Length, s = 0f;
            for (float t = 0f; t < 200f; t += Step)
            {
                float next = TankRide.Next(s, length, Step);
                Assert.GreaterOrEqual(next, s);
                Assert.LessOrEqual(next - s, TankRide.Speed * Step + 1e-3f);
                s = next;
            }
            Assert.AreEqual(length, s, 0.05f);
        }

        [Test]
        public void Tank_StaysOnTheRoad_AndGoesThroughTheGateOnly()
        {
            StreetCourse course = TankRide.Course;
            for (float s = 0f; s <= course.Length; s += 0.5f)
            {
                Vector3 p = course.Point(s);
                Assert.IsTrue(CheckpointPlan.InMap(p.x, p.z), $"{s} m");
                Assert.IsFalse(CheckpointPlan.InArena(p), $"{s} m");
                Assert.Less(p.x, CheckpointPlan.RiverWest, "not into the river");
                if (p.x > CheckpointPlan.WallWest - TankRide.HalfLength && p.x < CheckpointPlan.WallEast + TankRide.HalfLength)
                    Assert.Less(Mathf.Abs(p.z) + TankRide.HalfWidth, 5f, "in the gate passage");
                Assert.IsFalse(CheckpointPlan.CustomsHall.Contains(new Vector2(p.x, p.z)));
            }
        }

        [Test]
        public void Tank_FindsTheGate_BeforeItIsUnderIt()
        {
            Assert.IsFalse(TankRide.AtGate(BorderGate.X - TankRide.HalfLength - 2f));
            Assert.IsTrue(TankRide.AtGate(BorderGate.X - TankRide.HalfLength - 0.2f));
            Assert.IsTrue(TankRide.AtGate(BorderGate.X));
            Assert.IsFalse(TankRide.AtGate(BorderGate.X + TankRide.HalfLength + 2f));
        }

        // ---------- the balloon ----------

        [Test]
        public void Balloon_ClearsTheWall_AndLandsBeyondTheRiver()
        {
            Vector3 last = BalloonFlight.At(0f);
            for (float t = 0f; t <= BalloonFlight.Seconds; t += Step)
            {
                Vector3 p = BalloonFlight.At(t);
                Assert.Less((p - last).magnitude, 0.6f, $"jumps at {t}");
                if (CheckpointPlan.SectionAt(p.x, p.z) != null)
                    Assert.Greater(p.y, CheckpointPlan.WalkLevel + 2.5f, "over the heads on the wall walk");
                last = p;
            }
            Vector3 end = BalloonFlight.At(BalloonFlight.Seconds);
            Assert.AreEqual(0f, end.y, 0.05f);
            Assert.IsTrue(CheckpointPlan.IsFarSide(end));
            Assert.IsFalse(CheckpointPlan.InArena(end));
        }

        [Test]
        public void Balloon_NeverDropsWhereNobodyGetsIt()
        {
            foreach (float x in BalloonFlight.BallastX)
            {
                Vector3 below = BalloonFlight.At(BalloonFlight.TimeAt(x));
                Assert.AreEqual(x, below.x, 1f);
                Assert.IsTrue(CheckpointGround.Nearest(below, 1f, out Vector3 at), $"x {x}");
                Assert.Less(Vector2.Distance(new Vector2(below.x, below.z), new Vector2(at.x, at.z)), 12f, $"x {x}: far from the balloon");
                Assert.IsNull(CheckpointPlan.SectionAt(at.x, at.z));
            }
        }

        // ---------- the ground ----------

        [Test]
        public void Ground_IsNeverWallRiverMinesOrArena()
        {
            Assert.IsFalse(CheckpointGround.Open(-23f, 10f), "wall");
            Assert.IsFalse(CheckpointGround.Open(-12f, 40f), "wire");
            Assert.IsFalse(CheckpointGround.Open(58f, 40f), "river");
            Assert.IsFalse(CheckpointGround.Open(CheckpointPlan.BossHome.x, CheckpointPlan.BossHome.z), "arena");
            Assert.IsFalse(CheckpointGround.Open(CheckpointPlan.Eye.x, CheckpointPlan.Eye.z), "eye");
            Assert.IsFalse(CheckpointGround.Open(200f, 0f), "outside");
            foreach (Rect field in CheckpointPlan.MineFields)
                Assert.IsFalse(CheckpointGround.Open(field.center.x, field.center.y), "mines");
            for (float x = -CheckpointPlan.HalfX; x <= CheckpointPlan.HalfX; x += 5f)
                for (float z = -CheckpointPlan.HalfZ; z <= CheckpointPlan.HalfZ; z += 5f)
                    Assert.IsTrue(CheckpointGround.Nearest(new Vector3(x, 0f, z), 1f, out _), $"nothing open near {x} {z}");
        }

        // ---------- the suitcases ----------

        [Test]
        public void Suitcases_ClearTheRoofs_AndLandInTheOpen()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                BagThrow[] throws = LuggageThrows.Roll(seed);
                Assert.AreEqual(20, throws.Length);
                for (int i = 0; i < throws.Length; i++)
                {
                    BagThrow bag = throws[i];
                    string who = $"seed {seed} bag {i} to {bag.To}";
                    Assert.IsTrue(CheckpointGround.Open(bag.To.x, bag.To.z, 1f), who);
                    Assert.GreaterOrEqual(bag.Lands - bag.Leaves, LuggageThrows.LeastFlight - 1e-3f, who);
                    Assert.Less(bag.Height, 25f, who);
                    if (i > 0)
                        Assert.Greater(bag.Lands, throws[i - 1].Lands, who + ": they land in order");
                    for (int k = 0; k < i; k++)
                        Assert.Greater((throws[k].To - bag.To).magnitude, 3f, who + ": on another one");
                    for (float u = 0.05f; u < 0.97f; u += 0.03f)
                    {
                        Vector3 p = bag.At(Mathf.Lerp(bag.Leaves, bag.Lands, u));
                        var flat = new Vector2(p.x, p.z);
                        if (CheckpointPlan.CustomsHall.Contains(flat))
                            Assert.Greater(p.y, LuggageThrows.HallHeight, who + $" through the hall at {p}");
                        if (CheckpointPlan.Wall.Contains(flat))
                            Assert.Greater(p.y, LuggageThrows.WallHeight, who + $" through the wall at {p}");
                    }
                }
            }
        }

        [Test]
        public void Suitcases_NeverMoreInTheAir_ThanThereAreRings()
        {
            BagThrow[] throws = LuggageThrows.Roll(3);
            for (float t = 0f; t < LuggageThrows.Seconds; t += 0.1f)
                Assert.LessOrEqual(throws.Count(b => t >= b.Leaves && t < b.Lands), 4);
            Assert.Less(throws.Last().Lands, LuggageThrows.Seconds);
            Assert.GreaterOrEqual(throws[0].Leaves, LuggageThrows.WarnSeconds);
        }

        [Test]
        public void EverythingPacked_IsInTheCatalog()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsNotNull(catalog);
            foreach (string id in LostLuggage.Things().Concat(BorderOpen.Things()).Concat(PatchworkBalloon.Things()))
                Assert.IsTrue(catalog.TryGet(id, out _), id);
            var random = new System.Random(1);
            for (int i = 0; i < LuggageThrows.Count; i++)
                Assert.Greater(LostLuggage.Contents(i, random).Length, 0);
            Assert.AreEqual(3, LostLuggage.Contents(LuggageThrows.Count - 1, random).Length, "the last one is the best");
        }

        // ---------- the fireworks ----------

        [Test]
        public void FlatRockets_FlyOneAfterTheOther_AndNeverIntoTheWall()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                FireworkShow.Flat[] flats = FireworkShow.Roll(seed);
                Assert.AreEqual(FireworkShow.FlatRockets, flats.Length);
                float free = FireworkShow.WarnSeconds;
                foreach (FireworkShow.Flat flat in flats)
                {
                    Assert.GreaterOrEqual(flat.At - FireworkShow.LaneWarn, free, $"seed {seed}: a lane before the last rocket is gone");
                    free = flat.At + flat.Length / FireworkShow.FlatSpeed;
                    Assert.GreaterOrEqual(flat.Length, 5f, $"seed {seed}");
                    Assert.Less(flat.End.x, CheckpointPlan.WallWest, $"seed {seed}");
                    Assert.IsTrue(CheckpointPlan.InMap(flat.End.x, flat.End.z), $"seed {seed}");
                }
                Assert.Less(free, FireworkShow.Seconds);
            }
        }

        // ---------- the thunderstorm ----------

        [Test]
        public void Lightning_StrikesInTheOpen_NeverInAPassage_NeverTwiceInOnePlace()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                LightningPlan.Strike[] strikes = LightningPlan.Roll(seed);
                Assert.AreEqual(StrikeTarget.Mast, strikes[0].Target);
                Assert.IsTrue(strikes.Any(s => s.Target == StrikeTarget.Mines) && strikes.Any(s => s.Target == StrikeTarget.Wire));
                for (int i = 1; i < strikes.Length; i++)
                {
                    Vector3 at = strikes[i].Position;
                    Assert.IsTrue(LightningPlan.Allowed(strikes[i].Target, at), $"seed {seed} strike {i} at {at}");
                    Assert.IsNull(CheckpointPlan.SectionAt(at.x, at.z));
                    Assert.Less(at.x + LightningPlan.Radius, CheckpointPlan.RiverWest);
                    Assert.Greater((at - strikes[i - 1].Position).magnitude, LightningPlan.Radius * 3f, $"seed {seed} strike {i}");
                }
            }
            Assert.GreaterOrEqual(LightningPlan.Every, LightningPlan.RingSeconds, "one ring at a time");
        }

        [Test]
        public void EveryCabinet_OpensWithAStrike_AndStandsInItsStorey()
        {
            for (int i = 0; i < CheckpointLayout.Lockers.Length; i++)
            {
                Assert.Less(LightningPlan.StrikeOfLocker(i), LightningPlan.Strikes);
                CheckpointLayout.Locker locker = CheckpointLayout.Lockers[i];
                Assert.IsNotNull(CheckpointPlan.SectionAt(locker.Position.x, locker.Position.z), locker.Id);
                Assert.Less(locker.Position.y, CheckpointPlan.WalkLevel, locker.Id);
            }
        }

        // ---------- the exit, the shelter, the map ----------

        [Test]
        public void BorderHouse_NeedsAVisa_OrTheStorm()
        {
            var house = CheckpointLayout.Exits.Single(e => e.Id == "border_house");
            Assert.AreEqual(ExitRule.Visa, house.Rule);
            Assert.AreEqual("needs exit visa", ExitRules.Status(ExitRule.Visa, 0f, 100f, false, 0f, 0));
            Assert.AreEqual("", ExitRules.Status(ExitRule.Visa, 0f, 100f, false, 0f, 1));
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.Visa, 0f, 100f, false, 0f, 0));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Visa, 0f, 100f, false, 0f, 1));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Visa, 0f, 100f, true, 0f, 0), "the storm opens every exit");
        }

        [Test]
        public void Shelter_IsInTheWall_NotOnIt()
        {
            foreach (CheckpointPlan.Section section in CheckpointPlan.Sections)
            {
                var at = new Vector3(-23f, 0f, (section.South + section.North) * 0.5f);
                bool roof = section.Kind != CheckpointPlan.SectionKind.Breach;
                Assert.AreEqual(roof, StormToll.UnderRoofOfCheckpoint(at, 0f), section.Id);
                Assert.AreEqual(roof, StormToll.UnderRoofOfCheckpoint(at, 4f), section.Id);
                Assert.AreEqual(false, StormToll.UnderRoofOfCheckpoint(at, CheckpointPlan.WalkLevel), section.Id + " walk");
            }
            Assert.AreEqual(true, StormToll.UnderRoofOfCheckpoint(CheckpointPlan.Eye, 4f));
            Assert.AreEqual(true, StormToll.UnderRoofOfCheckpoint(new Vector3(CheckpointPlan.CustomsHall.center.x, 0f, CheckpointPlan.CustomsHall.center.y), 0f));
            Assert.IsNull(StormToll.UnderRoofOfCheckpoint(new Vector3(10f, 0f, -20f), 0f), "the poppies");
        }

        [Test]
        public void TheWholeMap_FitsOnTheMinimap()
        {
            const float Yaw = 45f;
            float size = MinimapMath.FitSize(new Vector2(CheckpointPlan.HalfX, CheckpointPlan.HalfZ), Yaw);
            foreach (float x in new[] { -CheckpointPlan.HalfX, CheckpointPlan.HalfX })
                foreach (float z in new[] { -CheckpointPlan.HalfZ, CheckpointPlan.HalfZ })
                {
                    Vector2 p = MinimapMath.WorldToMap(new Vector3(x, 0f, z), Vector2.zero, size, Yaw);
                    Assert.That(p.x, Is.InRange(-1e-3f, 1.001f));
                    Assert.That(p.y, Is.InRange(-1e-3f, 1.001f));
                }
        }

        [Test]
        public void MapWords_SayWhichStorey()
        {
            Assert.AreEqual("", MinimapView.BorderFloor(new Vector3(-23f, 0f, 0f), 0));
            Assert.AreEqual("WALL F1", MinimapView.BorderFloor(new Vector3(-23f, 4f, 0f), 1));
            Assert.AreEqual("WALL TOP", MinimapView.BorderFloor(new Vector3(-23f, 8f, 0f), 2));
            Assert.AreEqual("EYE F1", MinimapView.BorderFloor(CheckpointPlan.Eye, 1));
            Assert.AreEqual("", MinimapView.BorderStorey(CheckpointPlan.VisaDesks[0]));
            Assert.AreEqual(" (upstairs)", MinimapView.BorderStorey(CheckpointPlan.VisaDesks[1]));
        }

        [Test]
        public void Hud_SaysWhatRuns()
        {
            Assert.AreEqual("BORDER CLOSES 0:42", CheckpointDirector.Line("BORDER CLOSES ", 42f));
            Assert.AreEqual("", CheckpointDirector.Line("BORDER CLOSES ", 0f));
            Assert.AreEqual("7 BAGS LEFT", CheckpointDirector.Bags(7));
            Assert.AreEqual("LAST BAG", CheckpointDirector.Bags(1));
            Assert.AreEqual("", CheckpointDirector.Bags(0));
        }

        [Test]
        public void RiverBoat_StaysInTheRiver()
        {
            Assert.That(RiverBoat.LaneX, Is.InRange(CheckpointPlan.RiverWest + 1.5f, CheckpointPlan.RiverEast - 1.5f));
            Assert.Greater(RiverBoat.FromZ, CheckpointPlan.HalfZ);
            Assert.AreEqual(ExitRule.CallIn, CheckpointLayout.Exits.Single(e => e.Id == "river_boat").Rule);
        }
    }
}
