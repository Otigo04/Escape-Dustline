using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Loot;
using Dustline.Raid;
using Dustline.UI;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The six events of Rust Harbor, its exit with the lamp, its shelter from the storm and its map, without a scene.
    public class HarborEventTests
    {
        const float Step = 1f / 30f;
        const float Duration = 22f * 60f;
        const int Seeds = 200;

        static readonly HarborEvent[] Kinds = (HarborEvent[])System.Enum.GetValues(typeof(HarborEvent));

        // ---------- the plan ----------

        [Test]
        public void Plan_ThreeDifferentOnes_InTheirWindows_SameSeedSamePlan()
        {
            var seen = new HashSet<HarborEvent>();
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedHarborEvent[] plan = HarborEventPlan.Roll(seed, Duration);
                CollectionAssert.AreEqual(plan, HarborEventPlan.Roll(seed, Duration));
                Assert.AreEqual(3, plan.Length);
                Assert.AreEqual(3, plan.Select(p => p.Kind).Distinct().Count(), $"seed {seed}");
                for (int i = 0; i < plan.Length; i++)
                    Assert.That(plan[i].At / Duration, Is.InRange(HarborEventPlan.Windows[i].x, HarborEventPlan.Windows[i].y));
                seen.UnionWith(plan.Select(p => p.Kind));
            }
            CollectionAssert.AreEquivalent(Kinds, seen);
        }

        [Test]
        public void EveryEvent_HasItsWordsAndItsPlace()
        {
            Assert.AreEqual(Kinds.Length, Kinds.Select(HarborEventPlan.Banner).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(HarborEventPlan.MapLabel).Distinct().Count());
            foreach (HarborEvent kind in Kinds)
                Assert.AreEqual(HarborEventPlan.SpotOf(kind), HarborLayout.FindEvent(HarborEventPlan.SpotOf(kind)).Id, kind.ToString());
        }

        static float Longest => Mathf.Max(WhaleJumps.Seconds, LinerCall.Seconds, SpoutWay.Seconds,
            BargeDrift.WarnSeconds + BargeDrift.DriftSeconds + BargeDrift.BlastWarn + BargeDrift.UnloadSeconds + BargeDrift.SinkSeconds, ShoreLeave.Seconds, BloomTimes.Seconds);

        [Test]
        public void BetweenTwoEvents_ItIsCalm_AndTheLastOneIsOverBeforeTheStorm()
        {
            for (int i = 1; i < HarborEventPlan.PerRaid; i++)
                Assert.Greater((HarborEventPlan.Windows[i].x - HarborEventPlan.Windows[i - 1].y) * Duration, Longest + CheckpointAgenda.Calm);
            Assert.Less(HarborEventPlan.Windows[2].y * Duration + Longest, Duration - CheckpointAgenda.LastStart);
            Assert.Less(Longest, CheckpointAgenda.LastStart, "one that starts last is still done before the last call");
        }

        [Test]
        public void Agenda_StartsThemInOrder_OneAtATime()
        {
            PlannedHarborEvent[] plan = HarborEventPlan.Roll(7, Duration);
            CheckpointAgenda agenda = HarborEventPlan.Agenda(plan, Duration);
            Assert.AreEqual(-1, agenda.Next(plan[0].At - 1f, false), "too early");
            Assert.AreEqual(-1, agenda.Next(plan[0].At, true), "busy");
            Assert.AreEqual(0, agenda.Next(plan[0].At, false));
            agenda.Started(0);
            Assert.AreEqual(1, agenda.Next(plan[1].At, false));
        }

        [Test]
        public void EverythingFound_IsInTheCatalog()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsNotNull(catalog);
            foreach (string id in WhaleBreach.Things().Concat(GhostLiner.Things()).Concat(Waterspout.Things()).Concat(FireBarge.Things()).Concat(ShoreLeave.Things()).Concat(JungleBloom.Things()))
                Assert.IsTrue(catalog.TryGet(id, out _), id);
        }

        // ---------- the whale ----------

        [Test]
        public void Whale_LeapsWhole_AndOnlyOverFreeWater()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                WhaleJumps.Jump[] jumps = WhaleJumps.Roll(seed);
                Assert.AreEqual(WhaleJumps.Count, jumps.Select(j => j.Spot).Distinct().Count(), $"seed {seed}: another place every time");
                foreach (WhaleJumps.Jump jump in jumps)
                {
                    for (float u = 0f; u <= 1f; u += 0.1f)
                    {
                        Vector3 p = jump.At(u);
                        Assert.IsTrue(HarborPlan.IsBoatWater(p.x, p.z, 2.5f), $"seed {seed} at {p}");
                    }
                    Assert.Greater(jump.At(0.5f).y, HarborPlan.WaterY + 6f, "all of her is out of the water");
                    Assert.Less(jump.At(0f).y, HarborPlan.WaterY - 6f, "nothing of her shows before");
                    Assert.Less(jump.At(1f).y, HarborPlan.WaterY - 6f);
                }
            }
        }

        [Test]
        public void Waves_WarnTwoSeconds_ReachFourMeters_AndEndBeforeTheNextLeap()
        {
            var flooded = new HashSet<Vector3>();
            foreach (Vector3 spot in HarborLayout.WhaleSpots)
            {
                List<WhaleJumps.Wave> waves = WhaleJumps.WavesOf(spot);
                Assert.That(waves.Count, Is.InRange(1, 4), spot.ToString());
                foreach (WhaleJumps.Wave wave in waves)
                {
                    flooded.Add(wave.In);
                    Assert.GreaterOrEqual(wave.Hits, WhaleJumps.WaveWarn);
                    Assert.Less(WhaleJumps.AirSeconds + wave.Hits + WhaleJumps.FloodSeconds * 2.2f, WhaleJumps.Every - WhaleJumps.RingSeconds);
                    Assert.IsFalse(wave.Beside(wave.Middle));
                    Assert.IsTrue(wave.Beside(wave.Middle + wave.Along * (wave.Half + 0.5f)));
                    Assert.AreEqual(3f, wave.Depth(wave.Middle + wave.In * 3f), 0.01f);
                    for (float a = -1f; a <= 1f; a += 0.25f)
                    {
                        Vector3 dry = wave.Middle + wave.Along * (wave.Half * a * 0.98f) + wave.In * 0.5f, water = dry - wave.In;
                        Assert.IsFalse(HarborLayout.InWater(HarborLayout.Flat(dry)), $"{dry} is no quay");
                        Assert.IsTrue(HarborLayout.InWater(HarborLayout.Flat(water)), $"{water} is no water");
                    }
                }
            }
            Assert.IsTrue(flooded.Contains(Vector3.forward) && flooded.Contains(Vector3.right), "north quay and east quay");
        }

        // ---------- the liner ----------

        [Test]
        public void Liner_GlidesInWithoutAJump_AndLiesStillAtTheQuay()
        {
            float before = LinerCall.Near(0f);
            Vector3 last = LinerCall.At(before);
            for (float t = 0f; t <= LinerCall.Seconds; t += Step)
            {
                float near = LinerCall.Near(t);
                Vector3 p = LinerCall.At(near);
                Assert.Less((p - last).magnitude, 0.9f, $"jumps at {t}");
                last = p;
                if (t < LinerCall.MoorsAt || t > LinerCall.SailsAt)
                    continue;
                Assert.AreEqual(1f, near, 1e-4f);
                Assert.Less(Vector3.Distance(p, new Vector3(HarborLayout.LinerBerth.at.x, 0f, HarborLayout.LinerBerth.at.z)), 0.01f);
                Assert.AreEqual(HarborLayout.LinerBerth.yaw, LinerCall.YawAt(near), 0.01f);
            }
            Assert.Less(LinerCall.At(0f).x + LinerCall.HalfLength, -HarborPlan.HalfX, "she comes from out at sea");
        }

        [Test]
        public void Liner_LiesInTheWater_ClearOfTheCasino_WithTheGangwayOnTheQuay()
        {
            Vector3 berth = HarborLayout.LinerBerth.at;
            Rect hull = Rect.MinMaxRect(berth.x - LinerCall.HalfLength, berth.z - LinerCall.HalfWidth, berth.x + LinerCall.HalfLength, berth.z + LinerCall.HalfWidth);
            Assert.Less(hull.yMax, LinerCall.QuayZ);
            Assert.Less(LinerCall.QuayZ - hull.yMax, 1.5f, "a step away from the quay");
            Assert.IsFalse(hull.Overlaps(HarborPlan.Barge));
            Vector3 gangway = HarborLayout.LinerGangway;
            Assert.That(gangway.x, Is.InRange(hull.xMin + 3f, hull.xMax - 3f));
            Assert.IsFalse(HarborLayout.InWater(HarborLayout.Flat(gangway)));
            Assert.IsTrue(HarborGround.Nearest(gangway + Vector3.forward, 0.6f, out Vector3 ashore));
            Assert.Less((ashore - gangway).magnitude, 6f, "whoever is set ashore stands at the gangway");
        }

        [Test]
        public void Liner_KnowsWhoIsAboard()
        {
            Vector3 berth = HarborLayout.LinerBerth.at;
            Assert.IsTrue(LinerCall.Aboard(new Vector3(berth.x, 1.1f, berth.z)));
            Assert.IsTrue(LinerCall.Aboard(new Vector3(HarborLayout.LinerGangway.x, 1.1f, LinerCall.QuayZ - 0.4f)), "on the gangway");
            Assert.IsFalse(LinerCall.Aboard(HarborLayout.LinerGangway));
            Assert.IsFalse(LinerCall.Aboard(HarborPlan.Landings[0].Land));
            CollectionAssert.IsOrdered(LinerCall.Horns.Reverse());
            Assert.AreEqual(3, LinerCall.Horns.Length);
        }

        static BoatObstacle LinerAt(float near, BoatObstacle ship)
        {
            Vector3 at = LinerCall.At(near);
            ship.Center = new Vector2(at.x, at.z);
            ship.Half = new Vector2(LinerCall.HalfLength, LinerCall.HalfWidth);
            ship.Yaw = LinerCall.YawAt(near);
            return ship;
        }

        [Test]
        public void Liner_NeverTouchesCasinoOrFreighter_OnHerWholeWay()
        {
            for (float t = 0f; t <= LinerCall.Seconds; t += 0.1f)
            {
                float near = LinerCall.Near(t), a = LinerCall.YawAt(near) * Mathf.Deg2Rad;
                Vector3 at = LinerCall.At(near);
                for (float along = -LinerCall.HalfLength; along <= LinerCall.HalfLength; along += 1f)
                    foreach (float side in new[] { -LinerCall.HalfWidth, 0f, LinerCall.HalfWidth })
                    {
                        var p = new Vector2(at.x + Mathf.Cos(a) * along + Mathf.Sin(a) * side, at.z - Mathf.Sin(a) * along + Mathf.Cos(a) * side);
                        Assert.IsFalse(HarborPlan.Barge.Contains(p) || HarborPlan.Freighter.Contains(p), $"{p} at {t} s");
                        Assert.Less(p.y, LinerCall.QuayZ, $"through the quay at {t} s");
                    }
            }
        }

        // She covers "mole" for a while. It lies on the north quay, where one walks, and "market" stays free beside her. From everywhere on the water
        // the other five stay in reach, and the casino, which has no way by land, is one of them.
        [Test]
        public void Liner_LeavesFiveLandings_InReachOfEveryBoat()
        {
            var water = new BoatWaters();
            water.Add(LinerAt(1f, new BoatObstacle()));
            string[] free = HarborPlan.Landings.Where(l => water.Free(HarborLayout.Flat(l.Water))).Select(l => l.Id).ToArray();
            CollectionAssert.AreEquivalent(new[] { "market", "steps", "beach", "south", "barge" }, free);
            foreach (HarborPlan.Landing covered in HarborPlan.Landings.Where(l => !free.Contains(l.Id)))
                Assert.Greater(covered.Land.z, LinerCall.QuayZ, covered.Id + " is on the north quay");
            foreach (Vector2 from in new[] { new Vector2(-108f, -10f), new Vector2(-60f, -10f), new Vector2(-30f, 10f), new Vector2(10f, 8f), new Vector2(-70f, -38f) })
                foreach (string id in free)
                    Assert.IsTrue(Drives(water, from, HarborLayout.Flat(HarborPlan.Landings.Single(l => l.Id == id).Water)), $"{from} to {id}");
        }

        static bool Drives(BoatWaters water, Vector2 from, Vector2 to)
        {
            if (!water.Nearest(from, out from))
                return false;
            var boat = new BoatDrive(from, 0f);
            var pilot = new BoatPilot(water, from, to);
            for (float t = 0f; t < 44f; t += Step)
                if (pilot.Tick(Step, boat, water))
                    return (boat.Position - to).magnitude < 3f;
            return false;
        }

        // Whoever floats where she comes in, also between her and the quay, is pushed out and can drive on.
        [Test]
        public void Liner_PushesBoatsAside_AndHoldsNone()
        {
            foreach (Vector2 start in new[] { new Vector2(-84f, 11.4f), new Vector2(-44f, 11.4f), new Vector2(-58f, 11.4f), new Vector2(-75f, 5f), new Vector2(-92f, 11f), new Vector2(-104f, 8f), new Vector2(-50f, 2f) })
            {
                var water = new BoatWaters();
                var ship = LinerAt(0f, new BoatObstacle());
                water.Add(ship);
                water.Nearest(start, out Vector2 at);
                var boat = new BoatDrive(at, 90f);
                for (float t = LinerCall.FogSeconds; t < LinerCall.OpensAt + 6f; t += Step)
                {
                    LinerAt(LinerCall.Near(t), ship);
                    boat.Tick(Step, Vector2.zero, water);
                }
                Assert.IsTrue(water.Free(boat.Position), $"from {start} it is held at {boat.Position}");
                Assert.IsTrue(Drives(water, boat.Position, HarborLayout.Flat(HarborPlan.Landings.Single(l => l.Id == "steps").Water)), $"from {start} it cannot leave {boat.Position}");
            }
        }

        // ---------- the waterspout ----------

        [Test]
        public void Waterspout_StaysAwayFromStartsAndGrove()
        {
            for (float s = 0f; s <= SpoutWay.Course.Length; s += 1f)
            {
                Vector3 p = SpoutWay.Course.Point(s);
                Assert.IsTrue(HarborPlan.InMap(p.x, p.z), $"{s} m");
                Assert.Greater((p - HarborPlan.BossHome).magnitude, HarborPlan.ArenaRadius + SpoutWay.Radius, $"{s} m");
                foreach (Vector2 start in HarborLayout.PlayerStarts)
                    Assert.Greater((HarborLayout.Flat(p) - start).magnitude, 15f, $"{s} m");
            }
        }

        [Test]
        public void Waterspout_DropsInOrder_OneRingAtATimeForWhatHurts()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                SpoutWay.Drop[] drops = SpoutWay.Roll(seed);
                Assert.AreEqual(SpoutWay.Drops, drops.Length);
                for (int i = 1; i < drops.Length; i++)
                    Assert.Greater(drops[i].Lands, drops[i - 1].Lands);
                Assert.Greater(drops[0].Lands - SpoutWay.RingSeconds, SpoutWay.WarnSeconds);
                Assert.Less(drops.Last().Lands, SpoutWay.Seconds);
                SpoutWay.Drop[] heavy = drops.Where(d => d.What == SpoutWay.Load.Crate || d.What == SpoutWay.Load.Case).ToArray();
                Assert.AreEqual(3, heavy.Length);
                for (int i = 1; i < heavy.Length; i++)
                    Assert.Greater(heavy[i].Lands - heavy[i - 1].Lands, SpoutWay.RingSeconds);
                SpoutWay.Drop[] things = drops.Where(d => d.What == SpoutWay.Load.Things).ToArray();
                for (int i = 1; i < things.Length; i++)
                    Assert.Greater(things[i].Lands - things[i - 1].Lands, SpoutWay.RingSeconds);
            }
        }

        // ---------- the fire barge ----------

        [Test]
        public void FireBarge_KeepsToTheWater_AndTouchesTheEastQuay()
        {
            for (float s = 0f; s <= BargeDrift.Stop; s += 0.5f)
            {
                Vector3 p = BargeDrift.Along(s);
                Assert.IsTrue(HarborPlan.IsBoatWater(p.x, p.z, BargeDrift.HalfWidth), $"{s} m at {p}");
            }
            Assert.AreEqual(HarborPlan.Basin.xMax, BargeDrift.BlastAt.x, 0.6f);
            Assert.Greater(BargeDrift.Stop, BargeDrift.Course.Length * 0.8f);
        }

        [Test]
        public void FireBarge_CanBeSaved_WithEveryTool()
        {
            Assert.Less(BargeDrift.BoatSeconds, BargeDrift.DriftSeconds * 0.4f);
            Assert.LessOrEqual(Mathf.CeilToInt(1f / BargeDrift.HarpoonShare), 3);
            Assert.GreaterOrEqual(BargeDrift.BlastWarn, 3f);
            for (int i = 1; i < BargeDrift.Barrels; i++)
                Assert.Greater(BargeDrift.BarrelAt(i) - BargeDrift.BarrelAt(i - 1), BargeDrift.BarrelWarn, "one ring at a time");
            Assert.Less(BargeDrift.BarrelAt(BargeDrift.Barrels - 1), BargeDrift.WarnSeconds + BargeDrift.DriftSeconds);
            Assert.AreEqual(0f, BargeDrift.FromHull(Vector3.zero, Vector3.right, new Vector3(6f, 0f, 2f)), 1e-4f);
            Assert.AreEqual(2f, BargeDrift.FromHull(Vector3.zero, Vector3.right, new Vector3(0f, 0f, -5f)), 1e-4f);
            Assert.AreEqual(3f, BargeDrift.FromHull(Vector3.zero, Vector3.right, new Vector3(10f, 0f, 0f)), 1e-4f);
        }

        [Test]
        public void FireBarge_PushesBoatsAside_AndHoldsNone()
        {
            foreach (Vector2 start in new[] { new Vector2(-27f, -12.4f), new Vector2(0f, -12.4f), new Vector2(-44f, -12.4f), new Vector2(-64f, -13f), new Vector2(21.4f, 2f), new Vector2(18f, -14f) })
            {
                var water = new BoatWaters();
                var ship = new BoatObstacle { Half = new Vector2(BargeDrift.HalfWidth, BargeDrift.HalfLength) };
                water.Nearest(start, out Vector2 at);
                water.Add(ship);
                var boat = new BoatDrive(at, 90f);
                for (float t = 0f; t < BargeDrift.DriftSeconds + 5f; t += Step)
                {
                    float s = Mathf.Min(BargeDrift.Stop, t / BargeDrift.DriftSeconds * BargeDrift.Stop);
                    Vector3 p = BargeDrift.Along(s), way = BargeDrift.Course.Way(Mathf.Max(0.6f, s));
                    ship.Center = new Vector2(p.x, p.z);
                    ship.Yaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
                    boat.Tick(Step, Vector2.zero, water);
                }
                Assert.IsTrue(water.Free(boat.Position), $"from {start} it is held at {boat.Position}");
                water.Remove(ship);
                Assert.IsTrue(Drives(water, boat.Position, HarborLayout.Flat(HarborPlan.Landings.Single(l => l.Id == "beach").Water)), $"from {start} it cannot leave {boat.Position}");
            }
        }

        // ---------- the bloom ----------

        [Test]
        public void Fruits_LandInTheOpen_NeverMoreThanThereAreRings()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                BloomTimes.Throw[] throws = BloomTimes.Roll(seed);
                Assert.AreEqual(BloomTimes.Fruits, throws.Length);
                for (int i = 0; i < throws.Length; i++)
                {
                    BloomTimes.Throw one = throws[i];
                    Assert.IsTrue(HarborGround.Open(one.To.x, one.To.z, 0.5f), $"seed {seed} fruit {i} to {one.To}");
                    Assert.Less(HarborLayout.Flat(one.To - one.From).magnitude, 14f, $"seed {seed} fruit {i}");
                    if (i > 0)
                        Assert.AreNotEqual(throws[i - 1].Blossom, one.Blossom);
                    foreach (BloomFruit fruit in System.Enum.GetValues(typeof(BloomFruit)))
                        Assert.LessOrEqual(throws.Count(o => o.Fruit == fruit && one.Leaves >= o.Leaves && one.Leaves < o.Lands), 2, $"seed {seed}");
                }
                Assert.Less(throws.Last().Lands, BloomTimes.GrowSeconds + BloomTimes.FruitSeconds);
                Assert.GreaterOrEqual(throws.Count(o => o.Fruit == BloomFruit.Mango), 8);
                Assert.GreaterOrEqual(throws.Count(o => o.Fruit == BloomFruit.GoldBanana), 5);
            }
        }

        [Test]
        public void Blossoms_AreAllOpen_WhenTheFruitFlies()
        {
            for (int i = 0; i < HarborLayout.BloomSpots.Length; i++)
                Assert.LessOrEqual(BloomTimes.OpensAt(i) + 1.2f, BloomTimes.GrowSeconds);
        }

        // ---------- the ground ----------

        [Test]
        public void Ground_IsNeverWaterHouseOrGrove()
        {
            Assert.IsFalse(HarborGround.Open(0f, 0f), "basin");
            Assert.IsFalse(HarborGround.Open(HarborPlan.Barge.center.x, HarborPlan.Barge.center.y), "casino");
            Assert.IsFalse(HarborGround.Open(HarborPlan.Freighter.center.x, HarborPlan.Freighter.center.y), "freighter");
            Assert.IsFalse(HarborGround.Open(-90f, 60f), "stilt village");
            Assert.IsFalse(HarborGround.Open(HarborPlan.BossHome.x, HarborPlan.BossHome.z), "grove");
            Assert.IsFalse(HarborGround.Open(65f, 66f), "aquarium");
            Assert.IsFalse(HarborGround.Open(200f, 0f), "outside");
            Assert.IsTrue(HarborGround.Open(30f, 2f), "east quay");
            Assert.IsTrue(HarborGround.Open(-30f, 20f), "north quay");
        }

        [Test]
        public void DancersAndSafe_AreInAnchorStreet()
        {
            Assert.IsTrue(HarborPlan.AnchorStreet.Contains(HarborLayout.Flat(HarborEventPlan.Spot(HarborEvent.ShoreLeave))));
            Assert.IsTrue(HarborLayout.FindLandmark("karaoke").Holds(HarborLayout.Flat(HarborLayout.SafeSpot.at)));
            Assert.Less(ShoreLeave.DanceFrom + ShoreLeave.DanceSeconds, ShoreLeave.Seconds, "the music outlasts the dance");
        }

        // ---------- models and sounds ----------

        [Test]
        public void Content_AsksForEveryModelOnce_AndEverySoundHasAStandIn()
        {
            Assert.AreEqual(HarborContent.Needed.Length, HarborContent.Needed.Distinct().Count());
            foreach (HarborMovers.Flock flock in HarborMovers.Flocks)
                CollectionAssert.Contains(HarborContent.Needed, flock.Model);
            foreach (System.Reflection.FieldInfo field in typeof(HarborSounds).GetFields().Where(f => f.IsLiteral))
                Assert.IsTrue(HarborSounds.StandIns.ContainsKey((string)field.GetRawConstantValue()), field.Name);
        }

        [Test]
        public void Birds_FlyWithoutAJump_AndKeepOutOfTheGrove()
        {
            foreach (HarborMovers.Flock flock in HarborMovers.Flocks)
                for (int bird = 0; bird < flock.Count; bird++)
                    for (float t = 0f; t < 40f; t += Step)
                        Assert.Less((flock.At(bird, t + Step) - flock.At(bird, t)).magnitude, 0.5f);
            for (float t = 0f; t < 120f; t += Step)
            {
                Vector3 p = HarborMovers.ParrotAt(1, t, out _, out _);
                Assert.Less((HarborMovers.ParrotAt(1, t + Step, out _, out _) - p).magnitude, 1.2f, $"at {t}");
                Assert.IsFalse(HarborPlan.InArena(p), $"{p}");
            }
        }

        [Test]
        public void Particles_OfAirBoatAndEvents_StayBelow250() => Assert.LessOrEqual(HarborAmbience.MaxParticles + 36 + HarborSpray.Most + HarborSpray.MostDust, 250);

        // ---------- the exits, the shelter, the map ----------

        [Test]
        public void PilotBoat_NeedsTheLamp_OrTheStorm()
        {
            Assert.AreEqual(ExitRule.Lamp, HarborLayout.Exits.Single(e => e.Id == HarborLayout.PilotBoat).Rule);
            Assert.AreEqual(ExitRule.CallIn, HarborLayout.Exits.Single(e => e.Id == HarborLayout.NightSub).Rule);
            Assert.AreEqual("light the lighthouse", ExitRules.Status(ExitRule.Lamp, 0f, 100f, false, 0f, 0));
            Assert.AreEqual("", ExitRules.Status(ExitRule.Lamp, 0f, 100f, false, 0f, 1));
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.Lamp, 0f, 100f, false, 0f, 0));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Lamp, 0f, 100f, false, 0f, 1));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.Lamp, 0f, 100f, true, 0f, 0), "the storm opens every exit");
        }

        [Test]
        public void ExitBoats_LieInTheWater_NextToTheirExits()
        {
            foreach ((Vector3 at, string id) in new[] { (ExitBoat.PilotAt, HarborLayout.PilotBoat), (ExitBoat.SubAt, HarborLayout.NightSub) })
            {
                Assert.IsTrue(HarborLayout.InWater(HarborLayout.Flat(at)), id);
                var exit = HarborLayout.Exits.Single(e => e.Id == id);
                Assert.Less(Vector2.Distance(HarborLayout.Flat(at), HarborLayout.Flat(exit.Position)), 12f, id);
            }
        }

        [Test]
        public void Shelter_IsInTheHold_NotOnTheDeck()
        {
            var ship = new Vector3(-20f, 0f, -25f);
            Assert.AreEqual(true, StormToll.UnderRoofOfHarbor(ship, 0f));
            Assert.AreEqual(false, StormToll.UnderRoofOfHarbor(ship, 4f));
            Assert.AreEqual(true, StormToll.UnderRoofOfHarbor(new Vector3(12f, 0f, -25f), 8f));
            Assert.AreEqual(true, StormToll.UnderRoofOfHarbor(HarborPlan.LampSwitch, 8f));
            Assert.IsNull(StormToll.UnderRoofOfHarbor(new Vector3(30f, 0f, 0f), 0f), "the quay");
        }

        [Test]
        public void MapWords_SayWhichStorey()
        {
            Assert.AreEqual("", MinimapView.HarborFloor(new Vector3(-20f, 0f, -25f), 0));
            Assert.AreEqual("DECK", MinimapView.HarborFloor(new Vector3(-20f, 4f, -25f), 1));
            Assert.AreEqual("BRIDGE", MinimapView.HarborFloor(new Vector3(12f, 8f, -25f), 2));
            Assert.AreEqual("LAMP ROOM", MinimapView.HarborFloor(HarborPlan.LampSwitch, 2));
            Assert.AreEqual("UPSTAIRS", MinimapView.HarborFloor(new Vector3(62f, 4f, 29f), 1));
            Assert.AreEqual(" (lamp room)", MinimapView.HarborStorey(HarborPlan.LampSwitch));
        }

        [Test]
        public void Hud_SaysWhatRuns()
        {
            Assert.AreEqual("LINER LEAVES 0:42", HarborDirector.Line("LINER LEAVES ", 42f));
            Assert.AreEqual("", HarborDirector.Line("LINER LEAVES ", 0f));
        }
    }
}
