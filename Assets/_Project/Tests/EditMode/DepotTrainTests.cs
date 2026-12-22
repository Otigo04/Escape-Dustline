using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The timetable, the way of a train, the shunter's moves and the board of Tungelheim Depot, without a scene.
    public class DepotTrainTests
    {
        const float RaidSeconds = 1080f;
        const int Seeds = 60;

        [Test]
        public void Motion_StandsAtItsStop_AndNeverJumps()
        {
            foreach (TrainMotion m in new[] { DepotTimetable.FreightMotion(true), DepotTimetable.FreightMotion(false), DepotTimetable.Motion415(-14f), new TrainMotion(24f, 1f, 65f) })
            {
                float last = 0f;
                for (float t = 0f; t <= m.Duration; t += 0.05f)
                {
                    float way = m.WayAt(t);
                    Assert.GreaterOrEqual(way, last - 0.01f);
                    Assert.LessOrEqual(way - last, m.Speed * 0.05f + 0.02f);
                    last = way;
                }
                Assert.AreEqual(m.Way, m.WayAt(m.Duration), 0.1f);
                if (!m.Stops)
                    continue;
                Assert.AreEqual(m.StopAt, m.WayAt(m.ArriveTime), 0.05f);
                Assert.AreEqual(m.StopAt, m.WayAt(m.LeaveTime), 0.05f);
                Assert.AreEqual(m.Stand, m.LeaveTime - m.ArriveTime, 0.01f);
                Assert.AreEqual(0f, m.SpeedAt((m.ArriveTime + m.LeaveTime) * 0.5f));
            }
        }

        [Test]
        public void Motion_TimeAt_IsTheOtherWayRound()
        {
            TrainMotion m = DepotTimetable.FreightMotion(false);
            for (float way = 1f; way < m.Way; way += 3f)
                Assert.AreEqual(way, m.WayAt(m.TimeAt(way)), 0.1f, "way " + way);
        }

        [Test]
        public void SameSeed_SameTimetable()
        {
            DepotTimetable a = DepotTimetable.Roll(77, RaidSeconds), b = DepotTimetable.Roll(77, RaidSeconds);
            foreach (DepotService service in new[] { DepotService.Freight, DepotService.Express, DepotService.The415 })
            {
                Assert.AreEqual(a.Runs(service).Count, b.Runs(service).Count);
                for (int i = 0; i < a.Runs(service).Count; i++)
                    Assert.AreEqual(a.Runs(service)[i].Start, b.Runs(service)[i].Start);
            }
        }

        [Test]
        public void Gaps_AreAsPlanned()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                DepotTimetable table = DepotTimetable.Roll(seed, RaidSeconds);
                Gap(table.Runs(DepotService.Freight), DepotTimetable.FreightGapFrom, DepotTimetable.FreightGapTo);
                Gap(table.Runs(DepotService.Express), DepotTimetable.ExpressGapFrom, DepotTimetable.ExpressGapTo);
                for (int i = 1; i < table.Shunts.Count; i++)
                    Assert.That(table.Shunts[i] - table.Shunts[i - 1], Is.InRange(DepotTimetable.ShuntGapFrom - 0.01f, DepotTimetable.ShuntGapTo + 0.01f));
            }
        }

        static void Gap(IReadOnlyList<DepotRun> runs, float from, float to)
        {
            Assert.Greater(runs.Count, 5);
            for (int i = 1; i < runs.Count; i++)
                Assert.That(runs[i].Start - runs[i - 1].Start, Is.InRange(from - 0.01f, to + 0.01f));
        }

        [Test]
        public void NoTwoTrainsOnOneTrack()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                DepotTimetable table = DepotTimetable.Roll(seed, RaidSeconds);
                foreach (DepotService service in new[] { DepotService.Freight, DepotService.Express, DepotService.The415 })
                    for (int i = 1; i < table.Runs(service).Count; i++)
                        Assert.Greater(table.Runs(service)[i].Start, table.Runs(service)[i - 1].End, $"{service} seed {seed}");
            }
        }

        // Main and platform track lie side by side: with the freight that would be three moving trains.
        [Test]
        public void Express_NeverPassesWhileThe415Rolls()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                DepotTimetable table = DepotTimetable.Roll(seed, RaidSeconds);
                foreach (DepotRun express in table.Runs(DepotService.Express))
                    foreach (DepotRun evening in table.Runs(DepotService.The415))
                    {
                        float arrive = evening.Start + evening.Motion.ArriveTime, leave = evening.Start + evening.Motion.LeaveTime;
                        Assert.IsFalse(express.Start < arrive && express.End > evening.Start, "while it comes, seed " + seed);
                        Assert.IsFalse(express.Start < evening.End && express.End > leave, "while it leaves, seed " + seed);
                    }
            }
        }

        [Test]
        public void The415_StandsExactlyWhileItsExitIsOpen()
        {
            DepotTimetable table = DepotTimetable.Roll(5, RaidSeconds, -14f);
            Assert.AreEqual(ExitRules.TrainFirst, table.Runs(DepotService.The415)[0].Due, 0.01f);
            foreach (DepotRun run in table.Runs(DepotService.The415))
            {
                float arrive = run.Start + run.Motion.ArriveTime, leave = run.Start + run.Motion.LeaveTime;
                Assert.IsFalse(Open(arrive - 0.5f));
                Assert.IsTrue(Open(arrive + 0.5f));
                Assert.IsTrue(Open(leave - 0.5f));
                Assert.IsFalse(Open(leave + 0.5f));
            }
        }

        static bool Open(float elapsed) => ExitRules.IsOpen(ExitRule.Train, ExitRules.TrainFirst, elapsed, false);

        [Test]
        public void TrainExit_SaysWhenItComesAndLeaves()
        {
            Assert.AreEqual("train in 0:55", ExitRules.Status(ExitRule.Train, 255f, 200f, false));
            Assert.AreEqual("leaves in 0:35", ExitRules.Status(ExitRule.Train, 255f, 265f, false));
            Assert.AreEqual("train in 3:15", ExitRules.Status(ExitRule.Train, 255f, 300f, false));
            Assert.AreEqual("", ExitRules.Status(ExitRule.Train, 255f, 200f, true));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Train, 255f, 10f, true), "the storm opens every exit");
        }

        [Test]
        public void Freight_BringsCratesAndGuards()
        {
            int crates = 0, guards = 0;
            IReadOnlyList<DepotRun> runs = DepotTimetable.Roll(3, 3600f).Runs(DepotService.Freight);
            for (int i = 0; i < 12; i++)
            {
                crates += runs[i].Crate ? 1 : 0;
                guards += runs[i].Guards ? 1 : 0;
            }
            Assert.AreEqual(4, crates);
            Assert.AreEqual(3, guards);
            Assert.IsTrue(runs[0].West != runs[1].West, "they take turns");
        }

        // The rule of the yard: from south to north there is always a way, whatever the shunter does.
        [Test]
        public void Shunter_AlwaysLeavesAWay()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                ShuntYard yard = Yard();
                var random = new System.Random(seed);
                int last = -1, moves = 0;
                for (int round = 0; round < 15; round++)
                {
                    if (!yard.Find(random, last, out ShuntYard.Move move))
                        break;
                    moves++;
                    last = move.Siding;
                    float by = Mathf.Abs(move.By);
                    Assert.GreaterOrEqual(by, DepotLayout.WagonLength, "at least a wagon length");
                    for (float done = 0f; done <= by; done += 0.5f)
                        Assert.IsTrue(yard.OpenDuring(move, done), $"seed {seed} siding {move.Siding} at {done}");
                    yard.Finish(move);
                    for (int s = 0; s < yard.Sidings; s++)
                    {
                        Assert.IsTrue(yard.Open(s), $"seed {seed} siding {s}");
                        for (int i = 0; i < yard.Count(s); i++)
                        {
                            Assert.That(yard.Middle(s, i), Is.InRange(4.99f, 61.01f));
                            if (i > 0)
                                Assert.GreaterOrEqual(yard.Middle(s, i) - yard.Middle(s, i - 1), 10f - 0.001f, "wagons in each other");
                        }
                    }
                }
                Assert.AreEqual(15, moves, "he never runs out of work, seed " + seed);
            }
        }

        // as the DepotShunter sees it: from the east
        static ShuntYard Yard()
        {
            var yard = new ShuntYard(DepotPlan.SidingZ.Length, DepotPlan.SidingTo - DepotPlan.SidingFrom);
            foreach (DepotLayout.Wagon wagon in DepotLayout.Wagons)
                yard.Add(wagon.Siding, DepotPlan.SidingTo - wagon.X, DepotLayout.WagonLength * 0.5f);
            return yard;
        }

        [Test]
        public void Shunter_OwnWagons_LeaveAWay()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                const float length = 66f;
                var yard = new ShuntYard(1, length);
                foreach (float middle in ShuntYard.Row(new System.Random(seed), length, 5f))
                    yard.Add(0, middle, 5f);
                Assert.IsTrue(yard.Open(0), "seed " + seed);
                Assert.LessOrEqual(yard.Middle(0, yard.Count(0) - 1) + 5f, length + 0.01f);
            }
        }

        [Test]
        public void Flaps_TurnUntilTheyShowTheText()
        {
            var grid = new FlapGrid(2, 8);
            grid.Write(1, 0, 8, "The 4:15 and more");
            Assert.IsTrue(grid.Moving);
            int steps = 0;
            while (grid.Moving && steps < 100)
            {
                grid.Step();
                steps++;
            }
            Assert.Less(steps, FlapGrid.Alphabet.Length);
            string shown = "";
            for (int i = 0; i < 8; i++)
                shown += grid.At(1, i);
            Assert.AreEqual("THE 4:15", shown);
            Assert.AreEqual(' ', grid.At(0, 0));
            Assert.AreEqual(0, grid.Step());
        }

        [Test]
        public void Board_WordsFitTheirFields()
        {
            foreach (DepotService service in new[] { DepotService.Freight, DepotService.Express, DepotService.The415 })
                Assert.LessOrEqual(DepotDepartures.NameOf(service).Length, DepotBoard.TrainCells);
            Assert.AreEqual("04:15", DepotDepartures.BoardTime(ExitRules.TrainFirst));
            Assert.AreEqual(DepotBoard.TimeCells, DepotDepartures.BoardTime(1980f).Length);
            var next = new List<Departure> { new Departure("EXPRESS", 2, 100f), new Departure("THE 4:15", 3, 255f), new Departure("FREIGHT", 1, 300f) };
            Assert.AreEqual("EXPRESS 0:24   THE 4:15 2:59", DepotDepartures.HudLine(next, 76f));
            Assert.AreEqual("", DepotDepartures.HudLine(new List<Departure>(), 0f));
        }

        [Test]
        public void OutsideOfTheMap_NothingIsThere()
        {
            Assert.IsNull(DepotTurntable.Current);
            Assert.IsNull(DepotDirector.Current);
            Assert.AreEqual(Vector3.zero, TrainRide.VelocityOf(null));
        }
    }
}
