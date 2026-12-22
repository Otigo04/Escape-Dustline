using System.Collections.Generic;
using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class HarvestEventTests
    {
        const float Clock = 960f;

        [Test]
        public void StormOnce_AndTwoOthers_InsideTheirWindows()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                PlannedHarvestEvent[] plan = HarvestEventPlan.Roll(seed, Clock);
                Assert.AreEqual(3, plan.Length);
                var kinds = new HashSet<HarvestEvent>();
                int storms = 0;
                for (int i = 0; i < plan.Length; i++)
                {
                    Assert.IsTrue(kinds.Add(plan[i].Kind), "twice the same, seed " + seed);
                    if (i > 0)
                        Assert.Greater(plan[i].At, plan[i - 1].At, "seed " + seed);
                    if (plan[i].Kind != HarvestEvent.DustStorm)
                        continue;
                    storms++;
                    Assert.That(plan[i].At, Is.InRange(0.3f * Clock, 0.55f * Clock), "seed " + seed);
                }
                Assert.AreEqual(1, storms);
            }
        }

        [Test]
        public void SameSeed_SamePlan()
        {
            PlannedHarvestEvent[] a = HarvestEventPlan.Roll(77, Clock), b = HarvestEventPlan.Roll(77, Clock);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].At, b[i].At);
            }
        }

        [Test]
        public void EveryEvent_ComesUp_AndHasItsOwnBanner()
        {
            var kinds = new HashSet<HarvestEvent>();
            var banners = new HashSet<string>();
            for (int seed = 0; seed < 500; seed++)
                foreach (PlannedHarvestEvent e in HarvestEventPlan.Roll(seed, Clock))
                    if (kinds.Add(e.Kind))
                        banners.Add(HarvestEventPlan.Banner(e.Kind));
            Assert.AreEqual(5, kinds.Count);
            Assert.AreEqual(5, banners.Count);
        }

        [Test]
        public void EveryEventWithAPlace_HasAMapLabel()
        {
            foreach (HarvestEvent kind in System.Enum.GetValues(typeof(HarvestEvent)))
                Assert.AreEqual(kind == HarvestEvent.DustStorm, string.IsNullOrEmpty(HarvestEventPlan.MapLabel(kind)), kind.ToString());
        }

        [Test]
        public void Marks_LieOverTheCrop_ThatGrowsThere()
        {
            Wheat.Begin(new CropGrid(HarvestLayout.Fields, (x, z) => false, HarvestLayout.Half, 1));
            try
            {
                foreach (HarvestLayout.Field field in HarvestLayout.Fields)
                {
                    var at = new UnityEngine.Vector3(field.Area.center.x, 0f, field.Area.center.y);
                    if (Wheat.IsTall(at))
                        Assert.Greater(Wheat.TopAt(at), CropMeshes.Height(Wheat.Grid.KindOf(Wheat.Grid.IndexAt(at.x, at.z))), field.Id);
                }
                Assert.AreEqual(0f, Wheat.TopAt(new UnityEngine.Vector3(-1000f, 0f, 0f)));
            }
            finally
            {
                Wheat.End();
            }
        }

        [Test]
        public void NoMud_WithoutTheArm() => Assert.AreEqual(1f, PivotSprinkler.SpeedAt(UnityEngine.Vector3.zero));

        [Test]
        public void Storm_WarnsFirst_HoldsAndClears()
        {
            Assert.AreEqual(StormMath.FrontFrom, StormMath.Front(StormMath.WarnSeconds));
            Assert.Greater(StormMath.Front(StormMath.WarnSeconds + 1f), StormMath.FrontFrom);
            Assert.AreEqual(StormMath.FrontTo, StormMath.Front(100f));
            // the front starts outside of the map
            Assert.Less(StormMath.FrontFrom, -HarvestLayout.Half * 1.42f);
            Assert.AreEqual(1f, StormMath.Density(20f + 44f, 20f));
            Assert.AreEqual(0f, StormMath.Density(20f + StormMath.HoldSeconds + StormMath.ClearSeconds, 20f));
            Assert.AreEqual(1f, StormMath.SightAt(0f));
            Assert.AreEqual(0.45f, StormMath.SightAt(1f), 0.0001f);
        }
    }
}
