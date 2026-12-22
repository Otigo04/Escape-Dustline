using System;
using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // Which events a raid in Blackpine Forest has and when, what they are called, and the numbers behind them.
    public class ForestEventTests
    {
        const float RaidSeconds = 1200f;

        [Test]
        public void TwoDifferentEvents_InTheirWindows()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedForestEvent[] plan = ForestEventPlan.Roll(seed, RaidSeconds);
                Assert.AreEqual(2, plan.Length);
                Assert.AreNotEqual(plan[0].Kind, plan[1].Kind);
                Assert.That(plan[0].At, Is.InRange(ForestEventPlan.FirstFrom * RaidSeconds, ForestEventPlan.FirstTo * RaidSeconds));
                Assert.That(plan[1].At, Is.InRange(ForestEventPlan.LastFrom * RaidSeconds, ForestEventPlan.LastTo * RaidSeconds));
            }
        }

        [Test]
        public void SameSeed_SamePlan_AndEveryEventComesUp()
        {
            var seen = new HashSet<ForestEvent>();
            for (int seed = 0; seed < 100; seed++)
            {
                PlannedForestEvent[] a = ForestEventPlan.Roll(seed, RaidSeconds), b = ForestEventPlan.Roll(seed, RaidSeconds);
                for (int i = 0; i < a.Length; i++)
                {
                    Assert.AreEqual(a[i].Kind, b[i].Kind);
                    Assert.AreEqual(a[i].At, b[i].At);
                    seen.Add(a[i].Kind);
                }
            }
            Assert.AreEqual(Enum.GetValues(typeof(ForestEvent)).Length, seen.Count);
        }

        // Both are over before the exits of the storm open, even when the late one starts at the last moment.
        [Test]
        public void LateEvent_IsOverBeforeTheLastCall()
        {
            foreach (float seconds in new[] { WhiteStag.Seconds, WhiteoutMath.Seconds, MarketLights.Seconds, OpenSeason.Seconds })
                Assert.Less(ForestEventPlan.LastTo * RaidSeconds + seconds, RaidSeconds);
        }

        [Test]
        public void Names_AreThoseOfTheDesign()
        {
            Assert.AreEqual("THE WHITE STAG", ForestEventPlan.Banner(ForestEvent.WhiteStag));
            Assert.AreEqual("WHITEOUT", ForestEventPlan.Banner(ForestEvent.Whiteout));
            Assert.AreEqual("WOLF MOON", ForestEventPlan.Banner(ForestEvent.WolfMoon));
            Assert.AreEqual("THE LIGHTS COME ON", ForestEventPlan.Banner(ForestEvent.LightsComeOn));
            Assert.AreEqual("OPEN SEASON", ForestEventPlan.Banner(ForestEvent.OpenSeason));
            foreach (ForestEvent kind in Enum.GetValues(typeof(ForestEvent)))
                Assert.AreEqual(kind == ForestEvent.Whiteout, ForestEventPlan.MapLabel(kind) == "", kind.ToString());
        }

        [Test]
        public void Whiteout_WarnsFirst_ThenStays_ThenIsGone()
        {
            Assert.AreEqual(0f, WhiteoutMath.Snow(WhiteoutMath.Warn));
            Assert.AreEqual(1f, WhiteoutMath.Snow(WhiteoutMath.Warn + WhiteoutMath.Rise));
            Assert.AreEqual(1f, WhiteoutMath.Snow(WhiteoutMath.Warn + WhiteoutMath.Rise + WhiteoutMath.Hold - 0.01f));
            Assert.AreEqual(0f, WhiteoutMath.Snow(WhiteoutMath.Seconds), 0.0001f);
            Assert.AreEqual(1f, WhiteoutMath.SightAt(0f));
            Assert.AreEqual(WhiteoutMath.Sight, WhiteoutMath.SightAt(1f), 0.0001f);
        }

        // From wherever the player is, at least one clearing is neither around the corner nor too far away.
        [Test]
        public void Stag_HasAPlace_FromEverywhere()
        {
            for (float x = -80f; x <= 80f; x += 8f)
                for (float z = -80f; z <= 80f; z += 8f)
                    Assert.IsTrue(Array.Exists(ForestLayout.StagPlaces, p => (p - new Vector2(x, z)).magnitude >= WhiteStag.Nearest && (p - new Vector2(x, z)).magnitude <= WhiteStag.Farthest), $"{x}, {z}");
        }

        [Test]
        public void PlacesOfTheLayout_AreOnTheGround() => Assert.AreEqual(new Vector3(3f, 0f, -7f), ForestModels.Ground(new Vector2(3f, -7f)));

        [Test]
        public void EverySound_HasAStandInOfAnotherMap()
        {
            foreach (KeyValuePair<string, string> pair in ForestSounds.StandIns)
            {
                Assert.IsNotEmpty(pair.Value, pair.Key);
                Assert.IsFalse(ForestSounds.StandIns.ContainsKey(pair.Value), pair.Key);
            }
        }
    }
}
