using System.Collections.Generic;
using System.Linq;
using Dustline.Enemies;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The Weatherman without a scene: his weathers take turns, every warning can be walked out of, and a lightning rod is
    // always in reach to lure him to.
    public class WeathermanTests
    {
        const float Walk = WeathermanMath.PlayerWalk, Body = 0.45f, React = 0.35f, Step = 0.05f;

        static List<WeathermanAttack> Fight(float seconds, float distance, bool flies)
        {
            var plan = new WeathermanPlan();
            if (flies)
                plan.Inflate();
            var done = new List<WeathermanAttack>();
            for (float now = 0f; now < seconds; now += Step)
            {
                WeathermanAttack next = plan.Next(now, distance);
                if (next == WeathermanAttack.None)
                    continue;
                done.Add(next);
                now += WeathermanMath.Busy(next);
                plan.Done(next, now);
            }
            return done;
        }

        [Test]
        public void HisWeathers_TakeTurns_WithARestAfterEach()
        {
            CollectionAssert.AreEqual(new[]
            {
                WeathermanAttack.Gust, WeathermanAttack.Storm, WeathermanAttack.Rest, WeathermanAttack.Gust, WeathermanAttack.Hail, WeathermanAttack.Rest,
                WeathermanAttack.Gust, WeathermanAttack.Fog, WeathermanAttack.Rest, WeathermanAttack.Gust, WeathermanAttack.Storm
            }, Fight(120f, 8f, false).Take(11));
        }

        [Test]
        public void TheBalloon_ComesAtOnce_ThenEverySecondRound()
        {
            List<WeathermanAttack> fight = Fight(200f, 8f, true);
            Assert.AreEqual(WeathermanAttack.Balloon, fight[0]);
            var starts = fight.Where(a => a == WeathermanAttack.Gust || a == WeathermanAttack.Balloon).ToList();
            for (int i = 1; i < starts.Count; i++)
                Assert.AreNotEqual(starts[i - 1], starts[i]);
            Assert.IsTrue(Fight(40f, 2f, false).Contains(WeathermanAttack.Slam));
        }

        [Test]
        public void EveryWarning_CanBeWalkedOutOf()
        {
            Assert.LessOrEqual(WeathermanMath.GustHalf + Body, (WeathermanMath.GustLock - React) * Walk);
            Assert.Less(WeathermanMath.GustLock, WeathermanMath.GustAgain);
            Assert.LessOrEqual(WeathermanMath.HailRadius + Body, (WeathermanMath.HailWarn - React) * Walk);
            Assert.GreaterOrEqual(WeathermanMath.HailNear, WeathermanMath.HailRadius * 2f + 2f * Body - 0.2f);
            Assert.LessOrEqual(WeathermanMath.BoltRadius + Body, (WeathermanMath.BoltWarn - React) * Walk);
            Assert.LessOrEqual(WeathermanMath.SlamRadius + Body - 1.4f, (WeathermanMath.SlamWarn - React) * Walk);
        }

        [Test]
        public void TheStorm_IsSlowerThanAWalkingPlayer()
        {
            // from his toes: while he follows and while he stands
            float gained = 1.4f + (WeathermanMath.StormFollow - 0.6f) * (Walk - WeathermanMath.StormSpeed) + WeathermanMath.StormStill * Walk;
            Assert.GreaterOrEqual(gained, WeathermanMath.StormRadius + Body);
        }

        [Test]
        public void ARod_IsInReach_WhereverTheStormBegins()
        {
            for (float a = 0f; a < 360f; a += 15f)
                for (float r = 0f; r <= 9f; r += 1.5f)
                {
                    Vector3 boss = WeathermanArena.Home + LinemanMath.Turned(Vector3.forward, a) * r;
                    float least = WeathermanArena.Rods.Min(rod => BossMath.FlatDistance(rod, boss));
                    Assert.Less(least - WeathermanMath.RodReach, WeathermanMath.StormFollow * WeathermanMath.StormSpeed, $"{a}°, {r} m");
                }
        }

        [Test]
        public void TheRod_TakesHimOnlyClose()
        {
            Vector3 rod = WeathermanArena.Rods[1];
            Assert.AreEqual(1, WeathermanMath.RodFor(WeathermanArena.Rods, rod + Vector3.left * 2f));
            Assert.AreEqual(-1, WeathermanMath.RodFor(WeathermanArena.Rods, rod + Vector3.left * (WeathermanMath.RodReach + 0.5f)));
            Assert.Less(WeathermanArena.Rods.Min(r => BossMath.FlatDistance(r, WeathermanArena.Home)) - 20f, 0f);
            Assert.AreEqual(-1, WeathermanMath.RodFor(WeathermanArena.Rods, WeathermanArena.Home), "not from where he begins");
        }

        [Test]
        public void TheUmbrella_StopsTheFront_ButNotForever()
        {
            Assert.IsTrue(WeathermanMath.Covers(WeathermanAttack.None, false) && WeathermanMath.Covers(WeathermanAttack.Hail, false));
            Assert.IsFalse(WeathermanMath.Covers(WeathermanAttack.Rest, false) || WeathermanMath.Covers(WeathermanAttack.Open, false) || WeathermanMath.Covers(WeathermanAttack.Hail, true));
            Assert.Less(WeathermanMath.FrontFactor, 0.2f);
            Assert.Greater(WeathermanMath.MendSeconds, WeathermanMath.OpenSeconds * 2f);
        }

        [Test]
        public void TheField_IsTheOneOfTheMap()
        {
            Assert.AreEqual(WeathermanArena.Home.y, SignalPlan.GroundAt(WeathermanArena.Home.x, WeathermanArena.Home.z));
            Assert.Less(Vector2.Distance(SignalPlan.Of(SignalZone.WeatherGarden).Center, new Vector2(WeathermanArena.Home.x, WeathermanArena.Home.z)), 6f);
            SignalLayout.Spot[] rods = SignalLayout.Props.Where(p => p.Piece == "LightningRod").ToArray();
            Assert.AreEqual(rods.Length, WeathermanArena.Rods.Length);
            foreach (Vector3 rod in WeathermanArena.Rods)
                Assert.IsTrue(rods.Any(p => Vector2.Distance(new Vector2(p.X, p.Z), new Vector2(rod.x, rod.z)) < 0.1f), rod.ToString());
        }
    }
}
