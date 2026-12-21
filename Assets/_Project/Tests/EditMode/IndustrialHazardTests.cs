using System;
using Dustline.Combat;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;
using Kind = Dustline.Raid.IndustrialLayout.HazardKind;

namespace Dustline.Tests
{
    public class IndustrialHazardTests
    {
        // the transformer yard: 0.7 s warning, 1.2 s on, a beat of 4 s
        [TestCase(0f, HazardPhase.Warn)]
        [TestCase(0.69f, HazardPhase.Warn)]
        [TestCase(0.71f, HazardPhase.Hot)]
        [TestCase(1.89f, HazardPhase.Hot)]
        [TestCase(1.91f, HazardPhase.Idle)]
        [TestCase(3.99f, HazardPhase.Idle)]
        [TestCase(4.01f, HazardPhase.Warn)]
        [TestCase(4.71f, HazardPhase.Hot)]
        public void TheBeatChangesAtItsEdges(float time, HazardPhase expected)
        {
            HazardSpec s = HazardMath.For(Kind.Transformer);
            Assert.AreEqual(expected, HazardMath.Phase(time, s.Warn, s.On, s.Period));
            Assert.AreEqual(expected == HazardPhase.Hot, HazardMath.Hot(time, s.Warn, s.On, s.Period));
        }

        [Test]
        public void EveryBeatWarnsBeforeItHurts()
        {
            foreach (Kind kind in Enum.GetValues(typeof(Kind)))
            {
                HazardSpec s = HazardMath.For(kind);
                bool beats = s.Period > 0f || s.Triggered;
                if (beats)
                    Assert.GreaterOrEqual(s.Warn, 0.7f, kind.ToString());
                if (s.Period > 0f)
                    Assert.Greater(s.Period, s.Warn + s.On, kind + " never rests");
            }
        }

        [Test]
        public void OnlyTheTrainKillsFromFullHealthAtOnce()
        {
            foreach (Kind kind in Enum.GetValues(typeof(Kind)))
                if (kind != Kind.Train)
                    Assert.Less(HazardMath.For(kind).Blow, 100f, kind.ToString());
            Assert.GreaterOrEqual(HazardMath.For(Kind.Train).Blow, 100f);
        }

        [TestCase(20)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void DamagePerSecondIsTheSameAtEveryFrameRate(int framesPerSecond)
        {
            float clock = 0f, total = 0f;
            for (int i = 0; i < framesPerSecond * 4; i++)
                total += HazardMath.Damage(14f, HazardMath.Ticks(ref clock, 1f / framesPerSecond) * HazardMath.Tick, Team.Player, false);
            Assert.AreEqual(14f * 4f, total, 14f * HazardMath.Tick + 0.01f);
        }

        [Test]
        public void ALongFrameLosesNoDamage()
        {
            float clock = 0f;
            Assert.AreEqual(4, HazardMath.Ticks(ref clock, 1.1f));
            Assert.AreEqual(0.1f, clock, 1e-3f);
        }

        [Test]
        public void EnemiesTakeAQuarterInZonesThatNeverStop()
        {
            Assert.AreEqual(10f, HazardMath.Damage(10f, 1f, Team.Player, true), 1e-4f);
            Assert.AreEqual(2.5f, HazardMath.Damage(10f, 1f, Team.Enemy, true), 1e-4f);
            Assert.AreEqual(10f, HazardMath.Damage(10f, 1f, Team.Enemy, false), 1e-4f);
            // set off: slag, press and train hit both sides in full
            foreach (Kind kind in new[] { Kind.SlagChannel, Kind.Press, Kind.Train })
                Assert.IsFalse(HazardMath.For(kind).Permanent, kind.ToString());
        }

        [Test]
        public void HeatAndGasTakeTheirTime()
        {
            Assert.AreEqual(0f, HazardMath.Exposure(Kind.FurnaceHeat, 1.4f));
            Assert.AreEqual(1f, HazardMath.Exposure(Kind.FurnaceHeat, 1.6f));
            Assert.AreEqual(1f, HazardMath.Exposure(Kind.Gas, 2.9f));
            // 5 a second becomes 8
            Assert.AreEqual(8f, HazardMath.For(Kind.Gas).PerSecond * HazardMath.Exposure(Kind.Gas, 3.1f), 1e-3f);
        }

        [Test]
        public void ShapesKnowInsideAndDistance()
        {
            var area = new Rect(0f, 0f, 4f, 2f);
            Assert.IsTrue(HazardMath.Inside(area, 0f, new Vector3(3.9f, 5f, 1.9f)));
            Assert.IsFalse(HazardMath.Inside(area, 0f, new Vector3(4.1f, 0f, 1f)));
            Assert.AreEqual(5f, HazardMath.Distance(area, 0f, new Vector3(7f, 0f, 6f)), 1e-3f);
            var round = new Rect(-2f, -2f, 4f, 4f);
            Assert.IsTrue(HazardMath.Inside(round, 2f, new Vector3(1.9f, 0f, 0f)));
            Assert.IsFalse(HazardMath.Inside(round, 2f, new Vector3(1.9f, 0f, 1.9f)));
            Assert.AreEqual(1f, HazardMath.Distance(round, 2f, new Vector3(0f, 0f, 3f)), 1e-3f);
        }

        [TestCase(false, true, false, false)]
        [TestCase(true, true, false, true)]
        [TestCase(false, false, false, true)]
        [TestCase(false, true, true, true)]
        public void TheVaultLocksNobodyIn(bool foremanDown, bool powered, bool inside, bool open) =>
            Assert.AreEqual(open, HazardMath.VaultOpen(foremanDown, powered, inside));

        [Test]
        public void AnEventWaitsWhileThePlayerLeaves()
        {
            Assert.AreEqual(200f, HazardMath.StartAt(200f, 190f, true));
            Assert.AreEqual(200f, HazardMath.StartAt(200f, 200f, false));
            Assert.AreEqual(220f, HazardMath.StartAt(200f, 200f, true));
            // still there 20 s later: another 20 s
            Assert.AreEqual(240f, HazardMath.StartAt(220f, 220f, true));
        }

        [Test]
        public void TheTrainBrakesAndStops()
        {
            float before = HazardMath.TrainWayLeft(0f, FreightTrain.RunSeconds, 122f);
            Assert.AreEqual(122f, before, 1e-3f);
            float lastStep = float.MaxValue;
            for (int i = 1; i <= 11; i++)
            {
                float left = HazardMath.TrainWayLeft(i, FreightTrain.RunSeconds, 122f);
                Assert.Less(left, before);
                Assert.Less(before - left, lastStep);
                lastStep = before - left;
                before = left;
            }
            Assert.AreEqual(0f, HazardMath.TrainWayLeft(20f, FreightTrain.RunSeconds, 122f), 1e-4f);
        }

        [Test]
        public void TheTrainStandsClearOfTheHallStreet() => Assert.LessOrEqual(FreightTrain.EngineZ + 6f, -4f);

        [Test]
        public void TheLeakGrowsSlowerThanThePlayerWalks()
        {
            Assert.AreEqual(4f, HazardMath.LeakRadius(0f), 1e-4f);
            Assert.AreEqual(12f, HazardMath.LeakRadius(20f), 1e-4f);
            Assert.AreEqual(12f, HazardMath.LeakRadius(80f), 1e-4f);
            Assert.Less(HazardMath.LeakRadius(11f) - HazardMath.LeakRadius(10f), 2f);
        }

        [Test]
        public void EveryEventHasAPlace()
        {
            foreach (IndustrialEvent kind in Enum.GetValues(typeof(IndustrialEvent)))
                Assert.AreNotEqual(Vector3.zero, IndustrialDirector.PlaceOf(kind), kind.ToString());
        }

        static Health Body(Team team, float health)
        {
            var body = new GameObject("body").AddComponent<Health>();
            body.Configure(team, health);
            return body;
        }

        [Test]
        public void AKillCountsOnlyWhenThePlayerSetItOff()
        {
            var zone = new GameObject("press").AddComponent<HazardZone>();
            zone.Setup(new IndustrialLayout.Hazard { Id = "press", Kind = Kind.Press, Area = new Rect(-1f, -1f, 2f, 2f) });
            Health first = Body(Team.Enemy, 50f), second = Body(Team.Enemy, 50f), player = Body(Team.Player, 100f);
            try
            {
                Assert.IsTrue(zone.Strike(first, 80f));
                Assert.IsTrue(first.IsDead);
                Assert.IsFalse(KillCredit.IsPlayerKill(first));

                zone.CreditsPlayer = true;
                Assert.IsTrue(zone.Strike(second, 80f));
                Assert.IsTrue(KillCredit.IsPlayerKill(second));

                Assert.IsTrue(zone.Strike(player, 80f));
                Assert.AreEqual(20f, player.Current, 1e-3f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(zone.gameObject);
                UnityEngine.Object.DestroyImmediate(first.gameObject);
                UnityEngine.Object.DestroyImmediate(second.gameObject);
                UnityEngine.Object.DestroyImmediate(player.gameObject);
            }
        }
    }
}
