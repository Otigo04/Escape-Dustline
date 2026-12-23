using System.Collections.Generic;
using System.Linq;
using Dustline.Loot;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The five events, the tram and the two exits of Old Tungelheim, without a scene.
    public class OldTownEventTests
    {
        const float Step = 1f / 30f;
        const float Duration = 1320f;

        static readonly OldTownEvent[] Kinds = (OldTownEvent[])System.Enum.GetValues(typeof(OldTownEvent));

        // ---------- the plan ----------

        [Test]
        public void Plan_TwoDifferentOnes_InTheirWindows_SameSeedSamePlan()
        {
            var seen = new HashSet<OldTownEvent>();
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedOldTownEvent[] plan = OldTownEventPlan.Roll(seed, Duration), again = OldTownEventPlan.Roll(seed, Duration);
                CollectionAssert.AreEqual(plan, again);
                Assert.AreEqual(2, plan.Length);
                Assert.AreNotEqual(plan[0].Kind, plan[1].Kind, $"seed {seed}");
                Assert.That(plan[0].At / Duration, Is.InRange(OldTownEventPlan.FirstFrom, OldTownEventPlan.FirstTo));
                Assert.That(plan[1].At / Duration, Is.InRange(OldTownEventPlan.LastFrom, OldTownEventPlan.LastTo));
                seen.UnionWith(plan.Select(p => p.Kind));
            }
            CollectionAssert.AreEquivalent(Kinds, seen);
        }

        [Test]
        public void EveryEvent_HasItsWordsAndItsPlace()
        {
            Assert.AreEqual(Kinds.Length, Kinds.Select(OldTownEventPlan.Banner).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(OldTownEventPlan.MapLabel).Distinct().Count());
            foreach (OldTownEvent kind in Kinds)
                Assert.AreEqual(OldTownEventPlan.SpotOf(kind), OldTownLayout.FindEvent(OldTownEventPlan.SpotOf(kind)).Id, kind.ToString());
        }

        [Test]
        public void EverythingIsOver_BeforeTheStorm()
        {
            float stop = new StreetCourse(OldTownLayout.TramCourse, 0f, LastTram.HalfLength, LastTram.HalfWidth).Nearest(OldTownLayout.TramStop);
            float longest = Mathf.Max(LightsOn.Seconds, OperaNight.Seconds, RunawayFloat.Seconds, FallingHand.Seconds, TramMotion.Seconds(stop, 224f));
            Assert.Less(OldTownEventPlan.LastTo * Duration + longest, Duration - 120f);
        }

        // ---------- the tram ----------

        [Test]
        public void Tram_ComesInStopsAndLeaves_WithoutAJump()
        {
            const float Stop = 112f, Length = 224f;
            Assert.AreEqual(0f, TramMotion.At(TramMotion.WarnSeconds, Stop));
            float last = 0f;
            for (float t = 0f; t < TramMotion.Seconds(Stop, Length); t += Step)
            {
                float s = TramMotion.At(t, Stop);
                Assert.GreaterOrEqual(s, last - 1e-3f, $"backwards at {t}");
                Assert.LessOrEqual(s - last, TramMotion.Speed * Step * 1.02f + 1e-3f, $"jumps at {t}");
                if (TramMotion.Stands(t, Stop))
                    Assert.AreEqual(Stop, s, 1e-3f);
                last = s;
            }
            Assert.AreEqual(Length, TramMotion.At(TramMotion.Seconds(Stop, Length), Stop), 0.05f);
            Assert.AreEqual(20f, TramMotion.LeaveTime(Stop) - TramMotion.ArriveTime(Stop), 1e-3f);
        }

        [Test]
        public void Tram_StopsAtTheMarket_AndRunsClearOfTheHousesAndTheDeadOne()
        {
            var course = new StreetCourse(OldTownLayout.TramCourse, 0f, LastTram.HalfLength, LastTram.HalfWidth);
            Assert.Less((course.Point(course.Nearest(OldTownLayout.TramStop)) - OldTownLayout.TramStop).magnitude, 0.3f);
            Assert.GreaterOrEqual(OldTownLayout.TramNorthZ - OldTownLayout.TramSouthZ, LastTram.HalfWidth * 2f + 0.8f);
            for (float s = 0f; s <= course.Length; s += 1f)
            {
                Vector3 p = course.Point(s);
                foreach (float side in new[] { -LastTram.HalfWidth, LastTram.HalfWidth })
                    Assert.IsNull(OldTownPlan.HouseAt(p.x, p.z + side), $"{s} m");
            }
        }

        [Test]
        public void Tram_GetsOnFromItsOpenSideOnly()
        {
            var tram = new Vector3(0f, 0f, OldTownLayout.TramNorthZ);
            Assert.Greater(LastTram.HopGap(tram, tram + new Vector3(2f, 0f, LastTram.HalfWidth + 0.5f)), 0f);
            Assert.Less(LastTram.HopGap(tram, tram + new Vector3(2f, 0f, LastTram.HalfWidth + 2f)), 0f, "too far");
            Assert.Less(LastTram.HopGap(tram, tram + new Vector3(2f, 0f, -LastTram.HalfWidth - 0.5f)), 0f, "the closed side");
            Assert.Less(LastTram.HopGap(tram, tram + new Vector3(LastTram.HalfLength + 1f, 0f, LastTram.HalfWidth + 0.5f)), 0f, "past its end");
            Assert.IsTrue(LastTram.Aboard(tram, 0.5f, tram + new Vector3(3f, 1.6f, 0.7f), 0.5f));
            Assert.IsFalse(LastTram.Aboard(tram, 0.5f, tram + new Vector3(3f, 1.1f, 0.7f), 0f), "on the street");
            Assert.IsFalse(LastTram.Aboard(tram, 0.5f, tram + new Vector3(3f, 9.1f, 0.7f), 8f), "on a roof");
        }

        [Test]
        public void LastLine_StopsBeforeWhoeverWaits_InsideTheTunnel()
        {
            var exit = OldTownLayout.Exits.Single(e => e.Id == OldTownLayout.TramExit);
            Assert.AreEqual(ExitRule.CallIn, exit.Rule);
            Assert.IsTrue(OldTownPlan.InTunnel(exit.Position));
            float x = LastLine.StopX(exit.Position.x, 2.5f);
            Assert.Less(x + LastTram.HalfLength, exit.Position.x - 2.5f);
            Assert.Greater(x - LastTram.HalfLength, OldTownPlan.Tunnel.xMin);
        }

        // ---------- the float ----------

        [Test]
        public void Float_StaysOnTheStreets()
        {
            StreetCourse course = RunawayFloat.Course;
            for (float s = 0f; s <= course.Length; s += 0.5f)
            {
                Vector3 p = course.Point(s), way = course.Way(Mathf.Clamp(s, 0.5f, course.Length - 0.5f));
                Assert.AreEqual(0f, p.y, 1e-3f);
                foreach (float side in new[] { -RunawayFloat.HalfWidth, 0f, RunawayFloat.HalfWidth })
                {
                    Vector3 edge = p + new Vector3(way.z, 0f, -way.x) * side;
                    Assert.IsNull(OldTownPlan.HouseAt(edge.x, edge.z), $"in a house at {s} m {edge}");
                    Assert.Less(Mathf.Max(Mathf.Abs(edge.x), Mathf.Abs(edge.z)), OldTownPlan.Half, $"off the map at {s} m");
                }
            }
        }

        [Test]
        public void Rollers_HitOnlyWhatIsBeforeTheirNose_AtStreetLevel()
        {
            StreetCourse course = RunawayFloat.Course;
            Vector3 way = Vector3.right;
            Assert.IsTrue(course.Hits(Vector3.zero, way, new Vector3(course.HalfLength + 0.3f, 1.1f, 0f), 0f));
            Assert.IsFalse(course.Hits(Vector3.zero, way, new Vector3(course.HalfLength + 2f, 1.1f, 0f), 0f), "still far away");
            Assert.IsFalse(course.Hits(Vector3.zero, way, new Vector3(0f, 1.1f, course.HalfWidth), 0f), "stepped off at its side");
            Assert.IsFalse(course.Hits(Vector3.zero, way, new Vector3(course.HalfLength, 9.1f, 0f), 8f), "on a roof");
        }

        // ---------- lights, opera, hand ----------

        [Test]
        public void Shutters_NeverComeDownOnAnybody()
        {
            foreach (OldTownLayout.Vault vault in OldTownLayout.Shutters)
            {
                Assert.IsTrue(Shutter.Holds(vault, false, vault.Loot, 0f), vault.Id + ": from inside it always opens");
                Assert.IsTrue(Shutter.Holds(vault, true, vault.Door, 0f), vault.Id + ": on the threshold");
                Assert.IsFalse(Shutter.Holds(vault, false, vault.Inside(0f, -0.8f), 0f), vault.Id + ": it does not open from outside");
                Assert.IsFalse(Shutter.Holds(vault, true, vault.Inside(0f, -4f), 0f), vault.Id);
                Assert.IsTrue(vault.Area.Contains(new Vector2(vault.Loot.x, vault.Loot.z)), vault.Id);
            }
        }

        [Test]
        public void Windows_SomeAreAlwaysLit()
        {
            int lit = 0, all = 0;
            foreach (OldTownPlan.House house in OldTownPlan.Houses)
                for (int i = 0; i < 8; i++, all++)
                    lit += LightsOn.AlwaysLit(new Vector3(house.Area.x + i * 1.7f, i % 2 * 4f + 1.6f, house.Area.y)) ? 1 : 0;
            Assert.That(lit / (float)all, Is.InRange(0.15f, 0.55f));
        }

        [Test]
        public void Opera_LiftsTheTreasure_AndTakesItBackAtTheEnd()
        {
            Assert.AreEqual(0f, OperaNight.Lifted(0f));
            Assert.AreEqual(1f, OperaNight.Lifted(10f));
            Assert.AreEqual(1f, OperaNight.Lifted(OperaNight.Seconds - 5f));
            Assert.AreEqual(0f, OperaNight.Lifted(OperaNight.Seconds), 1e-4f);
            Assert.AreEqual(1f, OperaNight.Raised(20f));
            Assert.AreEqual(0f, OperaNight.Raised(OperaNight.Seconds), 1e-4f);
            Assert.IsTrue(OldTownPlan.Theatre.Contains(new Vector2(OperaNight.Place.x, OperaNight.Place.z)));
            Assert.IsTrue(OldTownPlan.Theatre.Contains(new Vector2(OperaNight.Beside.x, OperaNight.Beside.z)));
        }

        [Test]
        public void Hand_RainsThingsThatExist_AroundIt()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsNotNull(catalog);
            foreach (string id in FallingHand.Works())
            {
                Assert.IsTrue(catalog.TryGet(id, out ItemDefinition item), id);
                Assert.Greater(item.SellValue, 0, id);
            }
            var random = new System.Random(3);
            Assert.AreEqual(FallingHand.Gears, FallingHand.Roll(random).Count);
            for (int i = 0; i < FallingHand.Gears; i++)
            {
                Vector3 at = FallingHand.Landing(i, random);
                Assert.That((at - FallingHand.Place).magnitude, Is.InRange(2.3f, 7.1f));
                Assert.IsNull(OldTownPlan.HouseAt(at.x, at.z));
            }
        }

        // ---------- exits and words ----------

        [Test]
        public void TwoBells_OpenTheRope_AndTheStormDoesToo()
        {
            Assert.IsFalse(ExitRules.IsOpen(ExitRule.TwoBells, 0f, 900f, false, 0f, 1));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.TwoBells, 0f, 100f, false, 0f, 2));
            Assert.IsTrue(ExitRules.IsOpen(ExitRule.TwoBells, 0f, 1320f, true, 0f, 0));
            Assert.AreEqual("2 bells to go", ExitRules.Status(ExitRule.TwoBells, 0f, 10f, false, 0f, 0));
            Assert.AreEqual("1 bell to go", ExitRules.Status(ExitRule.TwoBells, 0f, 10f, false, 0f, 1));
            Assert.AreEqual("", ExitRules.Status(ExitRule.TwoBells, 0f, 10f, false, 0f, 3));
            Assert.AreEqual(ExitRule.TwoBells, OldTownLayout.Exits.Single(e => e.Id == OldTownLayout.RopeExit).Rule);
        }

        [Test]
        public void HudLine_TheMostUrgentFirst()
        {
            Assert.AreEqual("TRAM LEAVES 0:12", OldTownDirector.Line(12f, 40f, 30f));
            Assert.AreEqual("CURTAIN FALLS 0:40", OldTownDirector.Line(0f, 40f, 30f));
            Assert.AreEqual("POWER OFF 0:30", OldTownDirector.Line(0f, 0f, 30f));
            Assert.AreEqual("", OldTownDirector.Line(0f, 0f, 0f));
        }

        [Test]
        public void Content_NamesEveryModelOnce_AndMissesThemWhenEmpty()
        {
            CollectionAssert.AllItemsAreUnique(OldTownContent.Needed);
            var empty = ScriptableObject.CreateInstance<OldTownContent>();
            try
            {
                CollectionAssert.AreEquivalent(OldTownContent.Needed, empty.Missing());
            }
            finally
            {
                Object.DestroyImmediate(empty);
            }
        }

        [Test]
        public void Models_LookWhereTheyGo()
        {
            foreach (Vector3 way in new[] { Vector3.left, Vector3.right, Vector3.forward, new Vector3(0.6f, 0f, -0.8f) })
                Assert.Less((Quaternion.Euler(0f, OldTownModels.YawTo(way), 0f) * Vector3.back - way).magnitude, 1e-3f, way.ToString());
            Assert.AreEqual(OldTownLayout.TramYaw, OldTownModels.YawTo(Vector3.left), 1e-3f);
        }
    }
}
