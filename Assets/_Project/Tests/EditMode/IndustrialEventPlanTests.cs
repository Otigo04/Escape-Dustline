using Dustline.Raid;
using NUnit.Framework;

namespace Dustline.Tests
{
    public class IndustrialEventPlanTests
    {
        [Test]
        public void EveryEventWithAPlace_HasAMapLabel()
        {
            foreach (IndustrialEvent kind in System.Enum.GetValues(typeof(IndustrialEvent)))
                Assert.AreEqual(kind == IndustrialEvent.Blackout, string.IsNullOrEmpty(IndustrialEventPlan.MapLabel(kind)), kind.ToString());
        }

        [Test]
        public void TwoDifferentEvents_InsideTheirWindows()
        {
            for (int seed = 0; seed < 1000; seed++)
            {
                PlannedEvent[] plan = IndustrialEventPlan.Roll(seed);
                Assert.AreEqual(2, plan.Length);
                Assert.AreNotEqual(plan[0].Kind, plan[1].Kind, "seed " + seed);
                Assert.That(plan[0].At, Is.InRange(180f, 480f), "seed " + seed);
                Assert.That(plan[1].At, Is.InRange(660f, 960f), "seed " + seed);
            }
        }

        [Test]
        public void SameSeed_SamePlan()
        {
            PlannedEvent[] a = IndustrialEventPlan.Roll(77), b = IndustrialEventPlan.Roll(77);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].At, b[i].At);
            }
        }

        [Test]
        public void EveryEvent_ComesUp_AndHasItsOwnBanner()
        {
            var kinds = new System.Collections.Generic.HashSet<IndustrialEvent>();
            var banners = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 1000; seed++)
                foreach (PlannedEvent e in IndustrialEventPlan.Roll(seed))
                    if (kinds.Add(e.Kind))
                        banners.Add(IndustrialEventPlan.Banner(e.Kind));
            Assert.AreEqual(6, kinds.Count);
            Assert.AreEqual(6, banners.Count);
        }
    }
}
