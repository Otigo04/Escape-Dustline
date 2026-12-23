using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The machinery of Rust Harbor without a scene: boats, landings, devices, the edge of the quay, the great tank.
    public class HarborMechanicsTests
    {
        const float Step = 1f / 60f;

        static Vector2 Berth(int landing) => BoatMooring.Flat(HarborPlan.Landings[landing].Water);
        static int Landing(string id) => System.Array.FindIndex(HarborPlan.Landings, l => l.Id == id);

        static void Drive(BoatDrive boat, BoatWaters water, Vector2 steer, float seconds, float step = Step)
        {
            for (float t = 0f; t < seconds - 0.0001f; t += step)
                boat.Tick(step, steer, water);
        }

        // ---------- the boat ----------

        [Test]
        public void Boat_GetsUpToSpeedAndRunsOnWhenLetGo()
        {
            var water = new BoatWaters();
            var boat = new BoatDrive(new Vector2(-100f, -14f), 90f);
            Drive(boat, water, Vector2.right, 0.3f);
            Assert.That(boat.Pace, Is.InRange(1f, 5f), "softly");
            Drive(boat, water, Vector2.right, 1.7f);
            Assert.That(boat.Pace, Is.EqualTo(BoatDrive.Speed).Within(0.1f));
            Drive(boat, water, Vector2.zero, 0.5f);
            Assert.That(boat.Pace, Is.InRange(5f, 8.9f), "runs on");
            Drive(boat, water, Vector2.zero, 4f);
            Assert.That(boat.Pace, Is.LessThan(0.05f));
        }

        [Test]
        public void Boat_GoesWhereTheStickPoints()
        {
            var water = new BoatWaters();
            foreach (float yaw in new[] { 0f, 90f, 180f, 270f, 45f, 200f })
            {
                var boat = new BoatDrive(new Vector2(-88f, -14f), 0f);
                Vector2 way = BoatDrive.Way(yaw);
                Drive(boat, water, way, 1.6f);
                Assert.That(Vector2.Dot(boat.Velocity.normalized, way), Is.GreaterThan(0.95f), "stick at " + yaw);
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(boat.Yaw, yaw)), Is.LessThan(5f), "bow at " + yaw);
            }
        }

        [Test]
        public void Boat_DrivesTheSameAtAnyFrameRate()
        {
            var water = new BoatWaters();
            var fast = new BoatDrive(new Vector2(-100f, -14f), 0f);
            var slow = new BoatDrive(new Vector2(-100f, -14f), 0f);
            Drive(fast, water, new Vector2(1f, 0.2f), 2f, 1f / 100f);
            Drive(slow, water, new Vector2(1f, 0.2f), 2f, 1f / 20f);
            Assert.That((fast.Position - slow.Position).magnitude, Is.LessThan(0.5f));
        }

        // Every edge, from both sides: with the stick half into the wall it glides along at nearly full speed.
        [Test]
        public void Boat_GlidesAlongEveryEdge()
        {
            var water = new BoatWaters();
            (Vector2 from, Vector2 steer)[] edges =
            {
                (new Vector2(-10f, 11f), new Vector2(-1f, 1f)), (new Vector2(-55f, 11f), new Vector2(1f, 1f)), (new Vector2(21f, -8f), new Vector2(1f, 1f)),
                (new Vector2(-105f, -41f), new Vector2(1f, -1f)), (new Vector2(-40f, -15f), new Vector2(1f, -1f)), (new Vector2(-16f, -10f), new Vector2(-1f, 1f)),
            };
            foreach ((Vector2 from, Vector2 steer) in edges)
            {
                var boat = new BoatDrive(from, BoatDrive.YawOf(steer));
                Drive(boat, water, steer.normalized, 1.5f);
                Assert.That(boat.Pace, Is.GreaterThan(BoatDrive.Speed * 0.75f), "from " + from);
                Assert.IsTrue(water.Free(boat.Position), "from " + from);
            }
        }

        [Test]
        public void Boat_ComesRoundTheCornerOfTheQuay()
        {
            // along the beach side of the mouth, stick straight north east into the corner at (-62, -32)
            var water = new BoatWaters();
            var boat = new BoatDrive(new Vector2(-70f, -38f), 45f);
            Drive(boat, water, new Vector2(1f, 1f).normalized, 4f);
            Assert.That(boat.Position.x, Is.GreaterThan(-58f));
        }

        [Test]
        public void Boat_StopsHeadOnAndGetsAwayAgain()
        {
            var water = new BoatWaters();
            var boat = new BoatDrive(new Vector2(-50f, 4f), 0f);
            Drive(boat, water, Vector2.up, 3f);
            Assert.That(boat.Position.y, Is.EqualTo(HarborPlan.Basin.yMax - BoatWaters.Margin).Within(0.05f));
            Assert.That(boat.Pace, Is.LessThan(0.3f));
            Drive(boat, water, Vector2.down, 2f);
            Assert.That(boat.Position.y, Is.LessThan(6f));
        }

        // Somebody who turns the stick at random for a long time: always on the water, and it always gets away.
        [Test]
        public void Boat_NeverLeavesTheWaterAndNeverSticks()
        {
            var water = new BoatWaters();
            water.Add(new BoatObstacle(new Vector2(-75f, 6f), new Vector2(12f, 4f), 20f));
            water.Add(new BoatObstacle(new Vector2(-50f, -20f), new Vector2(3f, 5f), 50f));
            var random = new System.Random(4);
            var boat = new BoatDrive(Berth(Landing("steps")), 0f);
            for (int i = 0; i < 1500; i++)
            {
                float a = (float)random.NextDouble() * Mathf.PI * 2f;
                Drive(boat, water, new Vector2(Mathf.Sin(a), Mathf.Cos(a)), 0.2f + (float)random.NextDouble() * 1.5f, 1f / 30f);
                Assert.IsTrue(water.Free(boat.Position), "at " + boat.Position);
                Assert.IsTrue(HarborPlan.IsBoatWater(boat.Position.x, boat.Position.y, 1.6f), "at " + boat.Position);
                if (i % 50 != 0)
                    continue;
                bool away = false;
                for (int k = 0; k < 8 && !away; k++)
                {
                    var probe = new BoatDrive(boat.Position, boat.Yaw);
                    Drive(probe, water, BoatDrive.Way(k * 45f), 2f, 1f / 30f);
                    away = (probe.Position - boat.Position).magnitude > 4f;
                }
                Assert.IsTrue(away, "sticks at " + boat.Position);
            }
        }

        [Test]
        public void Boat_IsPushedAsideByWhatFloatsIn()
        {
            var water = new BoatWaters();
            var boat = new BoatDrive(new Vector2(-80f, -14f), 0f);
            var ship = new BoatObstacle(new Vector2(-112f, -14f), new Vector2(10f, 5f));
            water.Add(ship);
            for (int i = 0; i < 600; i++)
            {
                ship.Center += Vector2.right * 0.05f;
                boat.Tick(Step, Vector2.zero, water);
            }
            Drive(boat, water, Vector2.zero, 3f);
            Assert.IsTrue(water.Free(boat.Position));
            // and out from under something that lands on it
            var whale = new BoatObstacle(boat.Position, new Vector2(4f, 4f));
            water.Add(whale);
            Drive(boat, water, Vector2.zero, 4f);
            Assert.IsTrue(water.Free(boat.Position));
        }

        // ---------- landings ----------

        [Test]
        public void Landings_AreFreeWaterAndHaveRoomForASecondBoat()
        {
            var water = new BoatWaters();
            for (int i = 0; i < HarborPlan.Landings.Length; i++)
            {
                string id = HarborPlan.Landings[i].Id;
                Assert.IsTrue(water.Free(Berth(i)), id);
                Vector2 beside = BoatBerth.Beside(i, water);
                Assert.IsTrue(water.Free(beside), id + " beside");
                Assert.That((beside - Berth(i)).magnitude, Is.GreaterThan(5f), id);
                float along = Mathf.Abs(Vector2.Dot(BoatDrive.Way(BoatBerth.Yaw(i, 30f)), BoatMooring.Ashore(i)));
                Assert.That(along, Is.LessThan(0.01f), id + " lies along the edge");
            }
            foreach (string id in HarborPlan.BoatsAt)
                Assert.That(Landing(id), Is.GreaterThanOrEqualTo(0), id);
        }

        [Test]
        public void Mooring_NeedsOnlyToComeNearAndSlowDown()
        {
            var water = new BoatWaters();
            int market = Landing("market");
            var boat = new BoatDrive(new Vector2(-44f, 7f), 0f);
            var mooring = new BoatMooring(Landing("steps"));
            int landed = -1;
            for (int i = 0; i < 300 && landed < 0; i++)
            {
                boat.Tick(Step, Vector2.up, water);
                landed = mooring.Tick(Step, boat.Position, boat.Pace, Vector2.up);
            }
            Assert.That(landed, Is.EqualTo(market));
        }

        [Test]
        public void Mooring_LetsHimPassAndSetOff()
        {
            int steps = Landing("steps");
            var passes = new BoatMooring(-1);
            for (int i = 0; i < 120; i++)
                Assert.That(passes.Tick(Step, Berth(steps), 8f, Vector2.up), Is.EqualTo(-1), "too fast to land");
            Assert.That(passes.Offered, Is.EqualTo(steps));
            var setsOff = new BoatMooring(steps);
            for (int i = 0; i < 120; i++)
                Assert.That(setsOff.Tick(Step, Berth(steps), 0f, Vector2.zero), Is.EqualTo(-1), "has just got in");
            int ashore = -1;
            for (int i = 0; i < 60 && ashore < 0; i++)
                ashore = setsOff.Tick(Step, Berth(steps), 0f, BoatMooring.Ashore(steps));
            Assert.That(ashore, Is.EqualTo(steps), "wants out again");
        }

        [Test]
        public void EmptyBoat_FindsItsWayBetweenAllLandings()
        {
            var water = new BoatWaters();
            for (int from = 0; from < HarborPlan.Landings.Length; from++)
                for (int to = 0; to < HarborPlan.Landings.Length; to++)
                {
                    var boat = new BoatDrive(Berth(from), BoatBerth.Yaw(from, 0f));
                    var pilot = new BoatPilot(water, boat.Position, Berth(to));
                    float time = 0f;
                    while (!pilot.Tick(Step, boat, water) && time < 60f)
                        time += Step;
                    string way = HarborPlan.Landings[from].Id + " to " + HarborPlan.Landings[to].Id;
                    Assert.That(time, Is.LessThan(35f), way);
                    Assert.That((boat.Position - Berth(to)).magnitude, Is.LessThan(3f), way);
                }
        }

        // ---------- over the edge ----------

        [Test]
        public void Throws_EndInTheWaterOnlyWhenTheyReachIt()
        {
            var quay = new Vector3(-44f, 1.1f, 15f);
            Assert.IsTrue(SplashMath.Over(quay, Vector3.back * HarpoonGun.Throw, out Vector3 water));
            Assert.IsTrue(HarborLayout.InWater(BoatMooring.Flat(water)));
            Assert.IsFalse(SplashMath.Over(quay, Vector3.forward * HarpoonGun.Throw, out _), "inland");
            Assert.IsFalse(SplashMath.Over(new Vector3(-44f, 1.1f, 20f), Vector3.back * HarpoonGun.Throw, out _), "too far from the edge");
            Assert.IsFalse(SplashMath.Over(quay, Vector3.zero, out _));
        }

        [Test]
        public void Water_IsNotWhereSomethingCarries()
        {
            Assert.IsTrue(HarborSplash.OverWater(new Vector3(0f, 0f, 0f)));
            Assert.IsTrue(HarborSplash.OverWater(new Vector3(-100f, 0f, -10f)));
            Assert.IsFalse(HarborSplash.OverWater(new Vector3(-27f, 0f, -1f)), "casino");
            Assert.IsFalse(HarborSplash.OverWater(new Vector3(0f, 4f, -25f)), "freighter");
            Assert.IsFalse(HarborSplash.OverWater(new Vector3(-90f, 0f, 19f)), "mole");
            Assert.IsFalse(HarborSplash.OverWater(new Vector3(30f, 0f, 0f)), "east quay");
            foreach (HarborPlan.Landing landing in HarborPlan.Landings)
            {
                Assert.IsTrue(HarborSplash.OverWater(landing.Water), landing.Id);
                Assert.IsFalse(HarborSplash.OverWater(landing.Land), landing.Id);
            }
        }

        [Test]
        public void LifeRing_ComesAshoreOnLand()
        {
            foreach (Vector3 water in new[] { new Vector3(0f, 0f, 12f), new Vector3(22f, 0f, -10f), new Vector3(-55f, 0f, -30f), new Vector3(-90f, 0f, -42f), new Vector3(-100f, 0f, 10f) })
            {
                Vector3 shore = SplashMath.Shore(water);
                Assert.IsFalse(HarborLayout.InWater(BoatMooring.Flat(shore)), "from " + water);
                Assert.That((shore - water).magnitude, Is.LessThan(5f), "from " + water);
            }
        }

        // ---------- devices ----------

        [Test]
        public void Charge_RestsWhenUsedUpAndFillsWhenLeft()
        {
            var charge = new DeviceCharge(HarpoonGun.Shots, HarpoonGun.RestSeconds);
            for (int i = 1; i < HarpoonGun.Shots; i++)
                Assert.IsFalse(charge.Use(1f));
            Assert.IsTrue(charge.Use(1f), "the last one");
            Assert.IsFalse(charge.Ready);
            charge.Tick(HarpoonGun.RestSeconds - 0.1f, false);
            Assert.IsFalse(charge.Ready);
            Assert.IsTrue(charge.Tick(0.2f, false));
            Assert.That(charge.Left, Is.EqualTo(HarpoonGun.Shots));
            charge.Use(5f);
            charge.Tick(HarpoonGun.RestSeconds, true);
            Assert.That(charge.Left, Is.EqualTo(5f), "not while somebody stands at it");
            charge.Tick(HarpoonGun.RestSeconds, false);
            Assert.That(charge.Left, Is.EqualTo(10f));
        }

        [Test]
        public void Line_HitsWhoStandsInItOnItsHeight()
        {
            Vector3 a = new Vector3(0f, 1.4f, 0f), b = new Vector3(20f, 1.4f, 0f);
            Assert.IsTrue(LineHits.Near(a, b, new Vector3(12f, 1.1f, 0.5f), 0.75f, 1.3f, out _));
            Assert.IsFalse(LineHits.Near(a, b, new Vector3(12f, 1.1f, 1.5f), 0.75f, 1.3f, out _));
            Assert.IsFalse(LineHits.Near(a, b, new Vector3(12f, 5.1f, 0f), 0.75f, 1.3f, out _), "a storey higher");
            Assert.IsFalse(LineHits.Near(a, b, new Vector3(23f, 1.1f, 0f), 0.75f, 1.3f, out _), "behind the wall that stopped it");
        }

        [Test]
        public void GunsOnDeck_ShootPastTheRailing()
        {
            foreach ((Vector3 at, float yaw) in HarborPlan.Harpoons.Concat(HarborPlan.WaterCannons))
            {
                Vector3 pivot = at + Vector3.up * 1.4f, from = LineHits.PastTheRail(pivot, TurretRules.Facing(yaw));
                if (at.y < 2f)
                    Assert.That(from, Is.EqualTo(pivot));
                else
                    Assert.IsFalse(HarborPlan.Freighter.Contains(new Vector2(from.x, from.z)), at.ToString());
            }
        }

        [Test]
        public void Nets_AreEasyToHitButNotByAccident()
        {
            var net = new Vector3(0f, 4.6f, 12f);
            Assert.IsTrue(HarborShots.Meant(Vector3.zero, Vector3.forward, net, 22f));
            Assert.IsTrue(HarborShots.Meant(Vector3.zero, new Vector3(0.1f, 0f, 1f), net, 22f));
            Assert.IsFalse(HarborShots.Meant(Vector3.zero, new Vector3(0.4f, 0f, 1f), net, 22f));
            Assert.IsFalse(HarborShots.Meant(Vector3.zero, Vector3.back, net, 22f));
            Assert.IsFalse(HarborShots.Meant(new Vector3(0f, 0f, 10f), Vector3.forward, net, 22f), "he stands below it");
            Assert.IsFalse(HarborShots.Meant(new Vector3(0f, 0f, -20f), Vector3.forward, net, 22f));
        }

        // ---------- the great tank ----------

        [Test]
        public void Flood_SweepsTheWholeHallTowardsTheDoors()
        {
            Assert.That(TankRules.Front(0f), Is.EqualTo(HarborPlan.TankFlood.yMax));
            Assert.That(TankRules.Front(TankRules.FloodSeconds), Is.EqualTo(HarborPlan.TankFlood.yMin).Within(0.01f));
            var body = new Vector3(65f, 1.1f, 62f);
            Assert.IsFalse(TankRules.Reaches(body, 0.1f));
            Assert.IsTrue(TankRules.Reaches(body, 2f));
            Assert.IsFalse(TankRules.Reaches(new Vector3(65f, 1.1f, 45f), 2f), "outside");
            Assert.That(TankRules.Flow(body).z, Is.LessThan(-0.9f), "to the south door");
            Assert.That(TankRules.Flow(new Vector3(54f, 1.1f, 68f)).x, Is.LessThan(-0.9f), "to the west door");
        }

        [Test]
        public void Cracks_GrowWithEveryHit()
        {
            List<Vector2> small = TankRules.Crack(Vector2.zero, 1.1f, 6, new System.Random(1)), large = TankRules.Crack(Vector2.zero, 2.6f, 10, new System.Random(1));
            Assert.That(small.Count % 2, Is.Zero);
            Assert.That(large.Count, Is.GreaterThan(small.Count));
            Assert.That(large.Max(p => p.magnitude), Is.GreaterThan(small.Max(p => p.magnitude)));
        }

        // ---------- sounds ----------

        [Test]
        public void Sounds_HaveAStandIn()
        {
            foreach (System.Reflection.FieldInfo field in typeof(HarborPathSounds).GetFields())
                if (field.IsLiteral)
                    Assert.IsTrue(HarborPathSounds.StandIns.ContainsKey((string)field.GetRawConstantValue()), field.Name);
        }
    }
}
