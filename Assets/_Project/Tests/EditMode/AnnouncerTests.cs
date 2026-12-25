using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The Announcer without a scene: everything he announces can be done on foot, also after a correction.
    public class AnnouncerTests
    {
        const float Walk = AnnouncerMath.PlayerWalk, Body = 0.45f, React = 0.6f, Step = 0.05f;

        static List<AnnouncerAttack> Fight(AnnouncerPlan plan, float seconds)
        {
            var done = new List<AnnouncerAttack>();
            for (float now = 0f; now < seconds; now += Step)
            {
                AnnouncerAttack next = plan.Next(now);
                if (next == AnnouncerAttack.None)
                    continue;
                done.Add(next);
                now += AnnouncerMath.Busy(next, false);
                plan.Done(next, now);
            }
            return done;
        }

        static AnnouncerPlan Plan() => new AnnouncerPlan(new System.Random(5).Next);

        [Test]
        public void EveryRound_HasAllThree_ThenTheGlassIsOpen()
        {
            List<AnnouncerAttack> fight = Fight(Plan(), 90f);
            for (int i = 0; i + 4 <= fight.Count; i += 4)
            {
                CollectionAssert.AreEquivalent(new[] { AnnouncerAttack.Side, AnnouncerAttack.Still, AnnouncerAttack.Cover }, fight.Skip(i).Take(3));
                Assert.AreEqual(AnnouncerAttack.Rest, fight[i + 3]);
            }
        }

        [Test]
        public void DeadAir_ComesOnce_AtOnce()
        {
            AnnouncerPlan plan = Plan();
            plan.PhaseStarts(1);
            List<AnnouncerAttack> fight = Fight(plan, 120f);
            Assert.AreEqual(AnnouncerAttack.DeadAir, fight[0]);
            Assert.AreEqual(1, fight.Count(a => a == AnnouncerAttack.DeadAir));
        }

        [Test]
        public void TheBulletin_HasNewsBeforeEveryAnnouncement_AndTheProgrammeGoesOn()
        {
            AnnouncerPlan plan = Plan();
            plan.PhaseStarts(1);
            plan.PhaseStarts(2);
            List<AnnouncerAttack> fight = Fight(plan, 160f);
            CollectionAssert.AreEqual(new[]
            {
                AnnouncerAttack.DeadAir, AnnouncerAttack.News, AnnouncerAttack.Side, AnnouncerAttack.News, AnnouncerAttack.Still, AnnouncerAttack.News, AnnouncerAttack.Cover, AnnouncerAttack.News,
                AnnouncerAttack.Rest
            }, fight.Take(9));
            Assert.AreEqual(AnnouncerPlan.News, fight.Count(a => a == AnnouncerAttack.News));
            Assert.Greater(fight.Count, 12);
        }

        [Test]
        public void OneInFour_IsCorrected_ButNotBeforeHalf()
        {
            AnnouncerPlan plan = Plan();
            for (int i = 0; i < 20; i++)
                Assert.IsFalse(plan.Corrects());
            plan.PhaseStarts(1);
            for (int block = 0; block < 10; block++)
                Assert.AreEqual(1, Enumerable.Range(0, AnnouncerPlan.Block).Count(_ => plan.Corrects()));
        }

        [Test]
        public void TheSide_CanBeLeft_AlsoAfterTheCorrection()
        {
            float step = AnnouncerMath.SideEdge + Body;
            Assert.LessOrEqual(step, (AnnouncerMath.SideWarn - React) * Walk);
            // he ran the wrong way until the correction, and until he understood it
            float astray = (AnnouncerMath.CorrectAt - 0.35f) * Walk;
            Assert.LessOrEqual(astray + step, (AnnouncerMath.SideAfter - React) * Walk);
        }

        [Test]
        public void StandingStill_HasTimeToStop()
        {
            Assert.GreaterOrEqual(AnnouncerMath.StillWarn, React + 0.5f);
            Assert.GreaterOrEqual(AnnouncerMath.StillAfter, React + 0.5f);
            Assert.Greater(Walk, AnnouncerMath.StillSpeed * 2f);
            Assert.Less(AnnouncerMath.StillGrace, AnnouncerMath.StillSeconds * 0.5f);
        }

        [Test]
        public void TheWave_CanBeOutrun_FromBesideHim()
        {
            const float beside = 1.2f;
            Assert.LessOrEqual(AnnouncerMath.CoverReach + Body - beside, (AnnouncerMath.CoverWarn - React) * Walk);
            // corrected: in to him or out of the ring, from the middle of it
            float middle = (AnnouncerMath.RingNear + AnnouncerMath.RingFar) * 0.5f;
            Assert.LessOrEqual(middle - AnnouncerMath.RingNear + Body, (AnnouncerMath.CoverAfter - React) * Walk);
            Assert.IsTrue(AnnouncerMath.WaveHits(5f, true) && AnnouncerMath.WaveHits(5f, false));
            Assert.IsFalse(AnnouncerMath.WaveHits(3f, true) || AnnouncerMath.WaveHits(9f, false));
        }

        [Test]
        public void TheSides_AreOpposite_AndNamedAsOneSeesThem()
        {
            Vector3 line = new Vector3(0f, 0f, -1f), right = AnnouncerMath.SideOf(line, true), left = AnnouncerMath.SideOf(line, false);
            Assert.AreEqual(-1f, Vector3.Dot(right, left), 1e-4f);
            Assert.AreEqual(0f, Vector3.Dot(right, line), 1e-4f);
            Assert.IsTrue(AnnouncerMath.SideHits(Vector3.zero, right, line * 5f + right));
            Assert.IsFalse(AnnouncerMath.SideHits(Vector3.zero, right, line * 5f - right));
            Assert.AreEqual("left side", AnnouncerMath.SideName(-1f, 0.2f));
            Assert.AreEqual("right side", AnnouncerMath.SideName(1f, 1f));
            Assert.AreEqual("far side", AnnouncerMath.SideName(0.1f, 1f));
            Assert.AreEqual("near side", AnnouncerMath.SideName(0.1f, -1f));
        }

        [Test]
        public void TheGlass_IsClosedOnlyWhileHeAnnounces()
        {
            foreach (AnnouncerAttack a in System.Enum.GetValues(typeof(AnnouncerAttack)))
                Assert.AreEqual(AnnouncerMath.Glass(a), AnnouncerMath.FactorOf(a) < 1f, a.ToString());
            Assert.IsFalse(AnnouncerMath.Glass(AnnouncerAttack.None) || AnnouncerMath.Glass(AnnouncerAttack.News));
        }

        [Test]
        public void TheBulletin_KnowsWhatHappened()
        {
            Assert.AreEqual(AnnouncerPlan.News, AnnouncerMath.Bulletin(0, 0, false, false).Length);
            StringAssert.Contains("17 dead", AnnouncerMath.Bulletin(17, 3, true, false)[0]);
            StringAssert.Contains("one dead", AnnouncerMath.Bulletin(1, 3, true, false)[0]);
            StringAssert.Contains("Lineman", AnnouncerMath.Bulletin(17, 3, true, false)[2]);
            StringAssert.Contains("forecast", AnnouncerMath.Bulletin(17, 3, true, true)[2]);
        }

        [Test]
        public void TheVoice_CanBeWalkedOutOf()
        {
            Assert.LessOrEqual(AnnouncerMath.DropRadius + Body, (AnnouncerMath.DropWarn - 0.35f) * Walk);
            Assert.Greater(AnnouncerMath.DropEvery, AnnouncerMath.DropWarn);
        }

        [Test]
        public void TheStudio_IsTheOneOfTheMap()
        {
            Assert.AreEqual(AnnouncerArena.Home.y, SignalPlan.GroundAt(AnnouncerArena.Home.x, AnnouncerArena.Home.z));
            SignalLayout.Spot[] models = SignalLayout.Props.Where(p => p.Piece == "Loudspeaker").ToArray();
            for (int i = 0; i < AnnouncerArena.Speakers; i++)
            {
                Vector3 at = AnnouncerArena.Speaker(AnnouncerArena.Home, i, AnnouncerArena.ModelRing);
                Assert.IsTrue(models.Any(p => Vector2.Distance(new Vector2(p.X, p.Z), new Vector2(at.x, at.z)) < 0.3f), i.ToString());
                Vector3 stand = AnnouncerArena.Speaker(AnnouncerArena.Home, i, AnnouncerArena.SpeakerRing);
                Assert.AreEqual(AnnouncerArena.Home.y, SignalPlan.GroundAt(stand.x, stand.z));
            }
        }
    }
}
