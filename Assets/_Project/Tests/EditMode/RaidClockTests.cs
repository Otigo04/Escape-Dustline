using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    public class RaidClockTests
    {
        // with the waves that no map uses any more: the switch still has to work
        static RaidClockSettings Valeria() => new RaidClockSettings
            { Reinforcements = true, Minutes = 12f, ReinforceAt = 0.6f, WarnBefore = 120f, WaveEvery = 90f, WaveSize = 2, LastCallSeconds = 60f, OvertimeEvery = 30f, OvertimeWaveSize = 3, MaxAlive = 8 };

        // the fake clock: whole seconds, as a game at 1 fps would see them
        static List<RaidClockEvent> Run(RaidClock clock, float seconds, float step = 1f)
        {
            var all = new List<RaidClockEvent>();
            for (float t = 0f; t < seconds - 1e-4f; t += step)
                all.AddRange(clock.Advance(step));
            return all;
        }

        [Test]
        public void EventLine_NamesTheEventOnce_AndTellsHowFar()
        {
            string mark = Dustline.UI.MinimapView.EventText("Hay cart", 73.6f);
            Assert.AreEqual("! Hay cart  74 m", mark);
            Assert.AreEqual("! Hay cart", Dustline.UI.MinimapView.EventText("Hay cart", 3f));
            Assert.AreEqual(mark, Dustline.UI.RaidClockView.WithEvent("", mark));
            Assert.AreEqual("HAY CART 0:04, 74 m", Dustline.UI.RaidClockView.WithEvent("HAY CART 0:04", mark));
            Assert.AreEqual("HAY CART 0:04", Dustline.UI.RaidClockView.WithEvent("HAY CART 0:04", "! Hay cart"));
            Assert.AreEqual("POWER IS ON 0:57\n! Lotto machine", Dustline.UI.RaidClockView.WithEvent("POWER IS ON 0:57", "! Lotto machine"));
        }

        [Test]
        public void Calm_UntilSixtyPercent()
        {
            var clock = new RaidClock(Valeria());
            Assert.IsEmpty(Run(clock, 431f));
            Assert.AreEqual(RaidPhase.Calm, clock.Phase);
            Assert.AreEqual("4:49", clock.Display());
        }

        [Test]
        public void Reinforcements_StartWithAWave_ThenEveryNinetySeconds()
        {
            var clock = new RaidClock(Valeria());
            Run(clock, 431f);
            List<RaidClockEvent> e = Run(clock, 1.5f);
            Assert.AreEqual(RaidPhase.Reinforcements, clock.Phase);
            Assert.That(e.Select(x => x.ToString()), Is.EqualTo(new[] { "Phase Reinforcements 0", "Wave Reinforcements 2" }));

            // 432 + 90 = 522: the next wave, the warning at 600
            List<RaidClockEvent> later = Run(clock, 90f);
            Assert.AreEqual(1, later.Count(x => x.Kind == RaidClockEventKind.Wave));
            List<RaidClockEvent> warn = Run(clock, 78f);
            Assert.AreEqual(1, warn.Count(x => x.Kind == RaidClockEventKind.Warning));
        }

        [Test]
        public void Storm_OpensEveryExit_ThenOvertimeSendsHeavyWaves()
        {
            var clock = new RaidClock(Valeria());
            Run(clock, 719f);
            Assert.IsFalse(clock.ExitsForced);
            List<RaidClockEvent> storm = Run(clock, 1f);
            Assert.AreEqual(RaidPhase.LastCall, clock.Phase);
            Assert.IsTrue(clock.ExitsForced);
            Assert.That(storm.Any(x => x.Kind == RaidClockEventKind.Phase && x.Phase == RaidPhase.LastCall));
            Assert.AreEqual("STORM 1:00", clock.Display());

            List<RaidClockEvent> overtime = Run(clock, 60f);
            Assert.AreEqual(RaidPhase.Overtime, clock.Phase);
            Assert.That(overtime.Any(x => x.Kind == RaidClockEventKind.Wave && x.Count == 3));
            Assert.AreEqual(3, Run(clock, 90f).Count(x => x.Kind == RaidClockEventKind.Wave));
            Assert.AreEqual("+1:30", clock.Display());
        }

        [Test]
        public void OneLongStep_SkipsNothing()
        {
            var clock = new RaidClock(Valeria());
            List<RaidClockEvent> e = clock.Advance(800f);
            Assert.AreEqual(RaidPhase.Overtime, clock.Phase);
            Assert.That(e.Count(x => x.Kind == RaidClockEventKind.Phase), Is.EqualTo(3));
            Assert.That(e.Count(x => x.Kind == RaidClockEventKind.Wave), Is.EqualTo(2), "the first wave and the first of the storm");
        }

        [Test]
        public void Allowed_KeepsTheCapOfLivingReinforcements()
        {
            var clock = new RaidClock(Valeria());
            Assert.AreEqual(2, clock.Allowed(2, 0));
            Assert.AreEqual(1, clock.Allowed(3, 7));
            Assert.AreEqual(0, clock.Allowed(3, 9));
        }

        [Test]
        public void Maps_HaveClocks_SuburbsLongerThanValeria()
        {
            RaidMap valeria = RaidMaps.Get("valeria"), suburbs = RaidMaps.Get("suburbs");
            Assert.IsNotNull(valeria.Clock);
            Assert.IsNotNull(suburbs.Clock);
            Assert.That(valeria.Clock.Minutes, Is.InRange(10f, 15f));
            Assert.That(suburbs.Clock.Minutes, Is.GreaterThan(valeria.Clock.Minutes));
            Assert.That(valeria.ReinforcementSpots.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(suburbs.ReinforcementSpots.Length, Is.GreaterThanOrEqualTo(3));
            // the tutorial is no raid map: no clock there
            Assert.IsNull(RaidMaps.ForScene(Core.SceneNames.RaidTutorial));
            Assert.AreSame(valeria, RaidMaps.ForScene(Core.SceneNames.Raid));
        }

        [Test]
        public void ExitRules_TimedExitOpensLateOrInTheStorm()
        {
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.OpensAfter, 240f, 100f, false));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.OpensAfter, 240f, 240f, false));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.OpensAfter, 240f, 10f, true));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.CallIn, 0f, 0f, false));
            Assert.AreEqual("opens in 2:20", ExitRules.Status(ExitRule.OpensAfter, 240f, 100f, false));
            Assert.AreEqual("", ExitRules.Status(ExitRule.OpensAfter, 240f, 300f, false));
        }

        [Test]
        public void ExitRules_CallInHoldsLong_UntilTheStorm()
        {
            Assert.AreEqual(ExitRules.CallInHold, ExitRules.HoldSeconds(ExitRule.CallIn, false));
            Assert.AreEqual(ExitRules.Hold, ExitRules.HoldSeconds(ExitRule.CallIn, true));
        }

        [Test]
        public void ExitRules_OnlyACallInIsLoud_UntilTheStorm()
        {
            foreach (ExitRule rule in System.Enum.GetValues(typeof(ExitRule)))
            {
                Assert.AreEqual(rule == ExitRule.CallIn, ExitRules.IsLoud(rule, false), rule.ToString());
                Assert.IsFalse(ExitRules.IsLoud(rule, true), rule.ToString());
            }
        }

        // 8 to 9 seconds on every exit; the full skill saves a little, nothing gets it below 7.
        [Test]
        public void ExitRules_EveryExitTakesEightToNineSeconds_AndNeverLessThanSeven()
        {
            foreach (ExitRule rule in System.Enum.GetValues(typeof(ExitRule)))
            {
                if (rule != ExitRule.CallIn)
                    Assert.That(ExitRules.HoldSeconds(rule, false), Is.InRange(8f, 9f), rule.ToString());
                Assert.GreaterOrEqual(ExitRules.HoldSeconds(rule, false, 1f - 5 * Profile.SkillTree.ExtractionPerRank), ExitRules.ShortestHold, rule.ToString());
                Assert.AreEqual(ExitRules.ShortestHold, ExitRules.HoldSeconds(rule, false, 0.1f), rule.ToString());
            }
        }

        [Test]
        public void Reinforcements_NeverScavengers_HarderLaterAndInTheStorm()
        {
            RaidMap valeria = RaidMaps.Get("valeria");
            float early = RaidEscalation.ReinforcementDifficulty(valeria, 3f, false);
            float late = RaidEscalation.ReinforcementDifficulty(valeria, 11f, false);
            float storm = RaidEscalation.ReinforcementDifficulty(valeria, 13f, true);
            Assert.That(late, Is.GreaterThan(early));
            Assert.That(storm, Is.GreaterThan(late));
            Assert.That(RaidEscalation.ReinforcementDifficulty(RaidMaps.Get("suburbs"), 3f, false), Is.GreaterThan(early), "Suburbs sends harder ones");

            var random = new System.Random(5);
            for (int i = 0; i < 300; i++)
            {
                var (prefab, _) = RaidEscalation.PickReinforcement(i % 2 == 0 ? early : storm, random);
                Assert.AreNotEqual(Dustline.Enemies.EnemyRoster.Scavenger, prefab);
                CollectionAssert.DoesNotContain(Dustline.Enemies.EnemyRoster.Bosses, prefab);
            }
        }

        [Test]
        public void Valeria_SquadTiers_RoadPlain_CampHardest()
        {
            Assert.AreEqual(0f, ValeriaLayout.Difficulty(ValeriaZone.Roadside));
            Assert.That(ValeriaLayout.Difficulty(ValeriaZone.WarlordCamp), Is.GreaterThan(ValeriaLayout.Difficulty(ValeriaZone.GuardPost)));
            foreach (ValeriaLayout.Squad squad in ValeriaLayout.Squads)
                Assert.AreSame(squad, ValeriaLayout.Nearest(squad.Position + new Vector3(1f, 1.1f, -1f)), squad.Id);
        }
    }
}
