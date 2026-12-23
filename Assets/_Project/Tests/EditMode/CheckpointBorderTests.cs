using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The border of Checkpoint Zero without a scene: searchlights, alarm, gate, guns, mines, belt, raft and escape line.
    public class CheckpointBorderTests
    {
        const float Step = 0.02f;

        // ---------- searchlights ----------

        [Test]
        public void Beam_StaysOnItsPathAndIsNeverFasterThanPlanned()
        {
            foreach (CheckpointPlan.Searchlight light in CheckpointPlan.Searchlights)
            {
                var sweep = new BeamSweep(light.Path);
                Vector2 before = sweep.At(0f);
                Assert.That((before - light.Path[0]).magnitude, Is.LessThan(0.01f), light.Id);
                for (float t = Step; t <= sweep.Period; t += Step)
                {
                    Vector2 at = sweep.At(t);
                    Assert.That((at - before).magnitude, Is.LessThanOrEqualTo(CheckpointPlan.BeamSpeed * Step + 0.01f), light.Id + " at " + t);
                    before = at;
                }
                Vector2 end = sweep.At(sweep.Period * 0.5f - 0.1f);
                Assert.That((end - light.Path[light.Path.Length - 1]).magnitude, Is.LessThan(0.01f), light.Id + " turns at its end");
            }
        }

        [Test]
        public void Spot_SeesOnlyWhoStandsInItOnTheGround()
        {
            var spot = new Vector2(10f, 5f);
            Assert.IsTrue(SearchlightRules.InSpot(spot, new Vector3(12f, 1.1f, 5f), 0f));
            Assert.IsFalse(SearchlightRules.InSpot(spot, new Vector3(14f, 1.1f, 5f), 0f));
            Assert.IsFalse(SearchlightRules.InSpot(spot, new Vector3(10f, 9.1f, 5f), CheckpointPlan.WalkLevel), "the wall walk is above the light");
        }

        [Test]
        public void Roofs_HideFromTheLight()
        {
            Vector2 canopy = CheckpointPlan.Canopy.center;
            Assert.IsTrue(SearchlightRules.UnderRoof(new Vector3(canopy.x, 0f, canopy.y)));
            Assert.IsTrue(SearchlightRules.UnderRoof(new Vector3(-23f, 0f, 0f)), "the passage under the wall");
            Assert.IsFalse(SearchlightRules.UnderRoof(new Vector3(0f, 0f, 0f)), "the strip");
        }

        [Test]
        public void Light_EndsOnARoof()
        {
            var box = new BeamRoofs.Box(new Vector2(10f, 0f), new Vector2(8f, 4f), 90f, 5f);
            Assert.IsTrue(box.Covers(11.9f, 3.9f), "turned: 4 wide, 8 deep");
            Assert.IsFalse(box.Covers(13f, 0f));
            // from above onto the roof at 5, and past the house
            Assert.That(box.Enters(new Vector3(10f, 10f, 0f), new Vector3(10f, 0f, 0f)), Is.EqualTo(0.5f).Within(0.001f));
            Assert.That(box.Enters(new Vector3(0f, 10f, 9f), new Vector3(20f, 0f, 9f)), Is.EqualTo(1f));
            Assert.That(BeamRoofs.Reach(new Vector3(CheckpointPlan.Canopy.center.x, 0f, 0f), Vector3.right, CheckpointPlan.BeamRadius), Is.Zero);
        }

        [Test]
        public void Cone_IsGoneInsideTheHouseBelowTheLamp()
        {
            var room = new Vector3(-23f, 0f, 10f);
            Assert.IsTrue(SearchlightRules.IsBelow(false, room, 0f));
            Assert.IsTrue(SearchlightRules.IsBelow(false, room, 4f));
            Assert.IsFalse(SearchlightRules.IsBelow(false, room, CheckpointPlan.WalkLevel), "on the wall walk one sees it");
            Assert.IsFalse(SearchlightRules.IsBelow(true, room, 0f));
            Assert.IsTrue(SearchlightRules.IsBelow(true, CheckpointPlan.Eye, 4f));
            Assert.IsFalse(SearchlightRules.IsBelow(true, new Vector3(0f, 0f, 0f), 0f));
        }

        // Under a roof that is folded away the light would seem to come through the ceiling.
        [Test]
        public void Beams_KeepAwayFromTheCanopyAndTheCustomsHall()
        {
            foreach (CheckpointPlan.Searchlight light in CheckpointPlan.Searchlights)
            {
                var sweep = new BeamSweep(light.Path);
                for (float t = 0f; t <= sweep.Period; t += 0.25f)
                {
                    Vector2 at = sweep.At(t);
                    foreach (Rect roof in new[] { CheckpointPlan.Canopy, CheckpointPlan.CustomsHall })
                    {
                        var near = new Vector2(Mathf.Clamp(at.x, roof.xMin, roof.xMax), Mathf.Clamp(at.y, roof.yMin, roof.yMax));
                        Assert.That((near - at).magnitude, Is.GreaterThan(CheckpointPlan.BeamRadius), light.Id + " at " + at);
                    }
                }
            }
        }

        [Test]
        public void Meter_NeedsTimeInTheLightAndForgets()
        {
            var meter = new SpotMeter();
            Assert.IsFalse(meter.Tick(CheckpointPlan.SpottedAfter * 0.9f, true));
            Assert.That(meter.Share, Is.EqualTo(0.9f).Within(0.01f));
            meter.Tick(CheckpointPlan.SpottedAfter, false);
            Assert.That(meter.Share, Is.Zero);
            Assert.IsFalse(meter.Tick(CheckpointPlan.SpottedAfter * 0.5f, true));
            Assert.IsTrue(meter.Tick(CheckpointPlan.SpottedAfter * 0.6f, true));
            Assert.That(meter.Share, Is.Zero, "begins anew");
        }

        // ---------- alarm ----------

        [Test]
        public void Alarm_RingsRestsAndCanRingAgain()
        {
            var clock = new AlarmClock();
            Assert.IsTrue(clock.Raise());
            Assert.IsFalse(clock.Raise(), "rings already");
            clock.Tick(CheckpointPlan.AlarmSeconds - 0.1f);
            Assert.IsTrue(clock.Ringing);
            clock.Tick(0.2f);
            Assert.That(clock.Phase, Is.EqualTo(AlarmPhase.Pause));
            Assert.IsFalse(clock.Raise(), "not in the pause");
            clock.Tick(CheckpointPlan.AlarmPause + 0.1f);
            Assert.IsTrue(clock.Raise());
        }

        [Test]
        public void Silence_EndsTheAlarmAndHoldsTheNextOne()
        {
            var clock = new AlarmClock();
            clock.Raise();
            clock.Silence(90f);
            Assert.IsFalse(clock.Ringing);
            clock.Tick(80f);
            Assert.IsFalse(clock.Raise());
            clock.Silence(1f);
            Assert.That(clock.SilentLeft, Is.EqualTo(10f).Within(0.01f), "a shorter silence takes nothing away");
            clock.Tick(10.1f);
            Assert.IsTrue(clock.Raise());
        }

        // ---------- gate ----------

        [Test]
        public void Gate_WaitsOverSomebodyAndNeverCrushes()
        {
            var gate = new GateMotion();
            for (int i = 0; i < 1000; i++)
                Assert.IsFalse(gate.Tick(Step, true, true));
            Assert.That(gate.Bottom, Is.GreaterThanOrEqualTo(GateMotion.HeadRoom - 0.001f));
            Assert.IsFalse(gate.Blocks);
        }

        [Test]
        public void Gate_FallsShutOnceAndOpensAgain()
        {
            var gate = new GateMotion();
            int hits = 0;
            for (float t = 0f; t < GateMotion.FallSeconds + 1f; t += Step)
                hits += gate.Tick(Step, true, false) ? 1 : 0;
            Assert.That(hits, Is.EqualTo(1));
            Assert.IsTrue(gate.Blocks);
            for (float t = 0f; t < GateMotion.RiseSeconds + 0.1f; t += Step)
                gate.Tick(Step, false, false);
            Assert.That(gate.Down, Is.Zero);
            Assert.IsFalse(gate.Blocks);
        }

        // ---------- guns ----------

        [Test]
        public void Turret_SeesItsHalfCircleOnly()
        {
            var gun = new Vector3(-29f, 8f, 20f);
            Assert.IsTrue(TurretRules.InArc(gun, 270f, new Vector3(-45f, 1f, 20f)));
            Assert.IsFalse(TurretRules.InArc(gun, 270f, new Vector3(-10f, 1f, 20f)), "behind it");
            Assert.IsFalse(TurretRules.InArc(gun, 270f, new Vector3(-29f, 1f, 5f)), "along the wall");
            Assert.IsFalse(TurretRules.InArc(gun, 270f, new Vector3(-29f - TurretRules.Range - 1f, 1f, 20f)), "too far");
        }

        [Test]
        public void Shots_BeginOutsideTheWall()
        {
            foreach (Vector3 gun in CheckpointPlan.WallTurrets)
            {
                bool west = gun.x < -23f;
                Vector3 from = TurretRules.PastTheEdge(gun, new Vector3(west ? -1f : 1f, -0.4f, 0.5f));
                Assert.That(from.x, west ? Is.LessThan(CheckpointPlan.WallWest) : Is.GreaterThan(CheckpointPlan.WallEast));
                Assert.That(from.y, Is.EqualTo(gun.y).Within(0.001f));
            }
        }

        [Test]
        public void Guns_StandFreeBehindTheParapet()
        {
            foreach (Vector3 gun in CheckpointPlan.WallTurrets.Concat(CheckpointPlan.MannedGuns.Select(g => g.at)))
            {
                Vector3 at = TurretRules.BehindTheParapet(gun);
                // half a foot of 1.3 m, a parapet of 0.5 m
                Assert.That(at.x, Is.InRange(CheckpointPlan.WallWest + 1.15f, CheckpointPlan.WallEast - 1.15f));
                Assert.That((at - gun).magnitude, Is.LessThan(1.2f), "stays where the plan has it");
            }
        }

        [Test]
        public void Turret_ShowsItsAimBeforeEverySalvo()
        {
            var cycle = new TurretCycle();
            float shown = 0f, fixedFor = 0f;
            int shots = 0;
            for (float t = 0f; t < 20f; t += Step)
            {
                TurretPhase before = cycle.Phase;
                bool shot = cycle.Tick(Step, true, true);
                if (cycle.Phase == TurretPhase.Aim)
                {
                    shown += Step;
                    fixedFor = cycle.Follows ? 0f : fixedFor + Step;
                }
                if (shot && before == TurretPhase.Fire && shots++ % TurretCycle.Salvo == 0)
                {
                    Assert.That(shown, Is.GreaterThanOrEqualTo(TurretCycle.AimSeconds - 0.05f));
                    Assert.That(fixedFor, Is.GreaterThan(0.15f), "time to step out of the line");
                    shown = fixedFor = 0f;
                }
            }
            Assert.That(shots, Is.GreaterThan(TurretCycle.Salvo));
        }

        [Test]
        public void Turret_NeverShootsAsleepOrAtNobody()
        {
            var cycle = new TurretCycle();
            for (float t = 0f; t < 10f; t += Step)
                Assert.IsFalse(cycle.Tick(Step, true, false));
            for (float t = 0f; t < 2f; t += Step)
                cycle.Tick(Step, true, true);
            for (float t = 0f; t < 5f; t += Step)
                Assert.IsFalse(cycle.Tick(Step, false, true));
        }

        [Test]
        public void Gun_GetsTooHotAndCoolsDown()
        {
            var heat = new GunHeat();
            Assert.IsTrue(heat.Man());
            Assert.IsFalse(heat.Tick(GunHeat.ManSeconds - 0.1f));
            Assert.IsTrue(heat.Tick(0.2f));
            Assert.IsFalse(heat.Man());
            heat.Tick(GunHeat.CoolSeconds + 0.1f);
            Assert.IsTrue(heat.Man());
            heat.Tick(1f);
            heat.Leave();
            Assert.That(heat.CoolLeft, Is.EqualTo(GunHeat.LeastCool).Within(0.01f), "a short turn costs little");
        }

        // ---------- mines ----------

        [Test]
        public void Mines_LieInTheirFieldsAndOffThePaths()
        {
            for (int seed = 0; seed < 30; seed++)
                foreach (Rect field in CheckpointPlan.MineFields)
                {
                    List<Vector2> mines = BorderMineRules.Lay(field, new System.Random(seed), BorderMineRules.OffThePaths);
                    Assert.That(mines.Count, Is.GreaterThan(3), field.ToString());
                    foreach (Vector2 mine in mines)
                    {
                        Assert.IsTrue(field.Contains(mine));
                        Assert.IsFalse(CheckpointLayout.OnSafePath(mine, BorderMineRules.StepRadius));
                    }
                }
        }

        [Test]
        public void Mines_SameSeedSameField()
        {
            Rect field = CheckpointPlan.MineFields[0];
            CollectionAssert.AreEqual(BorderMineRules.Lay(field, new System.Random(7), _ => true), BorderMineRules.Lay(field, new System.Random(7), _ => true));
        }

        [Test]
        public void Chain_GoesFromNeighbourToNeighbour()
        {
            var mines = new[] { Vector2.zero, new Vector2(8f, 0f), new Vector2(4f, 0f), new Vector2(30f, 0f) };
            float[] at = BorderMineRules.Chain(mines, 0);
            Assert.That(at[0], Is.Zero);
            Assert.That(at[2], Is.EqualTo(BorderMineRules.ChainDelay(4f)).Within(0.001f));
            Assert.That(at[1], Is.EqualTo(2f * BorderMineRules.ChainDelay(4f)).Within(0.001f), "only over the one between");
            Assert.IsTrue(float.IsPositiveInfinity(at[3]), "too far away");
            Assert.That(BorderMineRules.ChainReach, Is.GreaterThan(BorderMineRules.BlastRadius));
        }

        // ---------- belt ----------

        static BeltPath Belt => new BeltPath(CheckpointLayout.BeltCourse, CheckpointLayout.BeltWidth);

        [Test]
        public void Belt_CarriesFromEveryPlaceToItsEnd([Values(false, true)] bool raging)
        {
            BeltPath belt = Belt;
            Vector3 end = belt.At(belt.Length);
            for (float start = 0f; start < belt.Length - 1f; start += 1.5f)
                foreach (float beside in new[] { -1f, 0f, 1f })
                {
                    Vector3 way = belt.Way(start), p = belt.At(start) + new Vector3(way.z, 0f, -way.x) * beside;
                    float t = 0f;
                    while (belt.Carries(p, BeltPath.Top, out float along, out Vector3 aside) && along < belt.Length - 0.05f && t < 60f)
                    {
                        p += belt.Step(along, aside, raging, Step);
                        t += Step;
                    }
                    Assert.That(t, Is.LessThan(60f), "stuck from " + start);
                    Assert.That((p - end).magnitude, Is.LessThan(1.5f), "from " + start + " beside " + beside);
                }
        }

        [Test]
        public void BeltPieces_LieUnderTheWholeCourse()
        {
            BeltPath belt = Belt;
            for (float along = 0.5f; along < belt.Length - 1f; along += 0.25f)
            {
                Vector3 at = belt.At(along);
                Assert.IsTrue(BeltPieces.All().Any(p => Mathf.Abs(at.x - p.X) <= 2.01f && Mathf.Abs(at.z - p.Z) <= 1.51f), "no belt at " + at);
            }
        }

        [Test]
        public void Crossing_IsNotFoughtByTheBelt([Values(false, true)] bool northwards)
        {
            BeltPath belt = Belt;
            foreach (float speed in new[] { 2f, 4f })
            {
                float side = northwards ? 1f : -1f;
                Vector3 own = Vector3.forward * (side * speed), p = new Vector3(BeltCrossing.X, 0f, 24f - side * 1.3f);
                float t = 0f;
                for (; Mathf.Abs(p.z - 24f) <= 1.3f && t < 5f; t += Step)
                {
                    p += own * Step;
                    if (belt.Carries(p, BeltPath.Top, out float along, out Vector3 aside))
                        p += belt.Step(along, aside, false, Step) * BeltCrossing.Share(p.x, own);
                }
                Assert.That(t, Is.LessThan(5f), "gets over");
                // the opening is 2.4 m wide, he is 1 m wide
                Assert.That(p.x - BeltCrossing.X, Is.InRange(0f, 1f), "at " + speed + " m/s");
            }
        }

        [Test]
        public void Crossing_CarriesRidersAsBefore()
        {
            Assert.That(BeltCrossing.Push, Is.LessThanOrEqualTo(0.25f));
            Assert.That(BeltCrossing.Share(BeltCrossing.X, Vector3.zero), Is.EqualTo(1f), "stands still");
            Assert.That(BeltCrossing.Share(BeltCrossing.X, Vector3.right * 4f), Is.EqualTo(1f), "walks along");
            Assert.That(BeltCrossing.Share(BeltCrossing.X + 5f, Vector3.forward * 4f), Is.EqualTo(1f), "elsewhere on the belt");
            CollectionAssert.AreEquivalent(new[] { -25f, -21f }, BeltPieces.All().Where(b => b.Kind == BeltPiece.Shape.Flat).Select(b => b.X));
        }

        [Test]
        public void BeltPieces_NeverLeaveTheirPattern()
        {
            for (float travel = 0f; travel < 5f; travel += 0.013f)
                foreach (bool turned in new[] { false, true })
                {
                    Assert.That(BeltPieces.Slide(travel, turned), Is.InRange(0f, 1f));
                    Assert.That(BeltPieces.Turn(travel, turned), Is.InRange(0f, 22.5f));
                }
            Assert.That(BeltPieces.Slide(0.2f, false), Is.LessThan(BeltPieces.Slide(0.3f, false)), "runs up");
            Assert.That(BeltPieces.Slide(0.2f, true), Is.GreaterThan(BeltPieces.Slide(0.3f, true)), "runs down");
        }

        [Test]
        public void Belt_LetsWalkersOffAndIgnoresOtherLevels()
        {
            Assert.That(BeltPath.Speed, Is.LessThan(4f), "slower than the player walks");
            Vector3 middle = Belt.At(5f);
            Assert.IsTrue(Belt.Carries(middle, BeltPath.Top, out _, out _));
            Assert.IsFalse(Belt.Carries(middle, 4f, out _, out _), "a floor above");
            Assert.IsFalse(Belt.Carries(middle + Vector3.forward * 1.5f, BeltPath.Top, out _, out _), "beside it");
        }

        [Test]
        public void Scanner_CountsOnlyTheWholeWayThroughTheWall()
        {
            var ride = new ScannerRide();
            int entered = 0;
            for (float x = -35f; x < -10f; x += 0.05f)
                entered += ride.Tick(Step, true, x) ? 1 : 0;
            Assert.That(entered, Is.EqualTo(1));
            Assert.IsTrue(ride.Ridden);

            var late = new ScannerRide();
            for (float x = -20f; x < -10f; x += 0.05f)
                late.Tick(Step, true, x);
            Assert.IsFalse(late.Ridden, "got on behind the scanner");

            var walked = new ScannerRide();
            walked.Tick(Step, true, -31f);
            walked.Tick(1f, false, -25f);
            walked.Tick(Step, true, -15f);
            Assert.IsFalse(walked.Ridden, "got off in between");
        }

        // ---------- raft ----------

        [Test]
        public void Raft_TakesItsTimeThereAndBack()
        {
            var raft = new RaftCrossing();
            Assert.That(raft.Share, Is.Zero);
            Assert.IsTrue(raft.Go());
            Assert.IsFalse(raft.Go(), "on its way");
            Assert.IsFalse(raft.Tick(RaftCrossing.Seconds - 0.1f));
            Assert.IsTrue(raft.Tick(0.2f));
            Assert.IsTrue(raft.East);
            Assert.That(raft.Share, Is.EqualTo(1f).Within(0.001f));
            Assert.IsTrue(raft.Go());
            raft.Tick(RaftCrossing.Seconds);
            Assert.That(raft.Share, Is.Zero.Within(0.001f));
        }

        // ---------- escape line ----------

        static LineRun Line => LineRun.Around(CheckpointPlan.EscapeLineFrom, CheckpointPlan.EscapeLineTo, CheckpointPlan.Eye, CheckpointPlan.EyeRadius);

        [Test]
        public void Line_GoesFromTheWallToTheVillageAroundTheEye()
        {
            LineRun line = Line;
            Assert.That((line.Feet(0f) - CheckpointPlan.EscapeLineFrom).magnitude, Is.LessThan(0.05f));
            Assert.That((line.Feet(line.Seconds) - CheckpointPlan.EscapeLineTo).magnitude, Is.LessThan(0.05f));
            var eye = new Vector2(CheckpointPlan.Eye.x, CheckpointPlan.Eye.z);
            Vector3 before = line.Feet(0f);
            for (float t = 0f; t <= line.Seconds; t += Step)
            {
                Vector3 at = line.Feet(t);
                Assert.That((new Vector2(at.x, at.z) - eye).magnitude, Is.GreaterThan(CheckpointPlan.EyeRadius + 0.7f), "into the tower at " + t);
                Assert.That((at - before).magnitude, Is.LessThan(0.5f), "a jump at " + t);
                before = at;
            }
        }

        [Test]
        public void Line_HangsUnderTheCableOfItsMasts()
        {
            LineRun line = Line;
            Assert.That(line.Feet(LineRun.HopSeconds).y, Is.EqualTo(CheckpointPlan.WalkLevel + LineRun.Rise).Within(0.05f), "off the wall before it goes");
            float lowest = float.MaxValue;
            for (float t = LineRun.HopSeconds; t < line.Seconds - 1.5f; t += Step)
                lowest = Mathf.Min(lowest, line.Feet(t).y);
            Assert.That(lowest, Is.GreaterThan(2f));
        }

        [Test]
        public void Line_IsStraightWhenNothingStandsInTheWay()
        {
            var line = LineRun.Around(CheckpointPlan.EscapeLineFrom, CheckpointPlan.EscapeLineTo, new Vector3(20f, 0f, -60f), 8f);
            Assert.That(line.Points.Count, Is.EqualTo(2));
        }

        // ---------- sounds ----------

        [Test]
        public void Sounds_HaveAStandIn()
        {
            foreach (KeyValuePair<string, string> pair in BorderSounds.StandIns)
                Assert.IsFalse(BorderSounds.StandIns.ContainsKey(pair.Value), pair.Key + " points at another new sound");
            Assert.That(BorderSounds.StandIns.Values.All(id => !string.IsNullOrEmpty(id)));
        }
    }
}
