using System.Linq;
using Dustline.Loot;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The five events of Valeria, without a scene.
    public class ValeriaEventTests
    {
        const float Duration = 720f;
        const int Grown = BeginnerValeria.LastFirstLevel + 1;

        static readonly ValeriaEvent[] Kinds = (ValeriaEvent[])System.Enum.GetValues(typeof(ValeriaEvent));

        [Test]
        public void Plan_TwoDifferentOnes_InTheirWindows_SameSeedSamePlan() =>
            PlaceEventGround.Plan(Kinds.Length, Duration, seed => ValeriaEventPlan.Roll(seed, Duration, Grown));

        [Test]
        public void FirstLevels_GetOnlyWhatHelpsOrDoesNoHarm()
        {
            for (int level = 1; level <= BeginnerValeria.LastFirstLevel; level++)
                PlaceEventGround.Plan(3, Duration, seed => ValeriaEventPlan.Roll(seed, Duration, level));
            CollectionAssert.DoesNotContain(ValeriaEventPlan.KindsAt(1), (int)ValeriaEvent.ChapelBell);
            CollectionAssert.DoesNotContain(ValeriaEventPlan.KindsAt(BeginnerValeria.LastFirstLevel), (int)ValeriaEvent.RunawayHay);
            Assert.AreEqual(Kinds.Length, ValeriaEventPlan.KindsAt(Grown).Length);
        }

        [Test]
        public void EveryEvent_HasItsWords()
        {
            Assert.AreEqual(Kinds.Length, Kinds.Select(ValeriaEventPlan.Banner).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(ValeriaEventPlan.MapLabel).Distinct().Count());
        }

        [Test]
        public void EverythingIsOver_BeforeTheStorm() => PlaceEventGround.Times(Duration, Mathf.Max(ChapelBell.Seconds,
            RunawayHay.WarnSeconds + RunawayHay.Course().Length / RunawayHay.Speed + 3f, StuckTrader.Seconds + StuckTrader.WorkSeconds, HenRun.SecondsOf(HenRun.Course()), PondFog.Seconds));

        [Test]
        public void EverythingFound_IsInTheCatalog()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsNotNull(catalog);
            foreach (string id in HenRun.Things())
                Assert.IsTrue(catalog.TryGet(id, out _), id);
        }

        [Test]
        public void Models_AreInTheContent()
        {
            PlaceEventContent content = PlaceEventContent.Load();
            Assert.IsNotNull(content);
            Assert.IsNotNull(content.hayCart);
            Assert.IsNotNull(content.van);
            Assert.IsNotNull(content.handCart);
        }

        // ---------- the hay cart ----------

        [Test]
        public void HayCart_KeepsToTheRoad_AndTouchesNothing()
        {
            var props = PlaceEventGround.Solid(ValeriaDressing.Generate().Concat(ValeriaDressing.Stories()));
            StreetCourse course = RunawayHay.Course();
            foreach (var (s, p) in PlaceEventGround.Sweep(course))
            {
                foreach (ValeriaLayout.Structure house in ValeriaLayout.Structures)
                    Assert.IsFalse(house.Inside(p, 0.5f), $"{house.Id} at {s} m");
                foreach (PropSpot prop in props)
                    Assert.Greater(PlaceEventGround.Distance(p, prop), 0.3f, $"{prop.Piece} {prop.Position} at {s} m");
            }
            for (float s = 0f; s <= course.Length; s += 1f)
                Assert.IsTrue(ValeriaLayout.Roads.Any(r => r.DistanceTo(new Vector2(course.Point(s).x, course.Point(s).z)) < 2f), $"off the road at {s} m");
        }

        [Test]
        public void HayCart_BruisesButNeverKills_AndIsNoFasterThanOneCanStepAside()
        {
            for (float health = 0.5f; health <= 100f; health += 0.5f)
                Assert.Less(RunawayHay.Bruise(health) * 1.9f, health);
            Assert.AreEqual(RunawayHay.PlayerHit, RunawayHay.Bruise(100f));
            Assert.GreaterOrEqual(RunawayHay.WarnSeconds, 4f);
        }

        // ---------- the places ----------

        static void Free(Vector3 at, float radius, string what)
        {
            foreach (ValeriaLayout.Structure house in ValeriaLayout.Structures)
                Assert.IsFalse(house.Inside(at, radius + 0.5f), $"{what} in {house.Id}");
            foreach (SuburbsLayout.Blocker blocker in ValeriaLayout.Blockers)
                Assert.IsFalse(Wider(blocker.Area, radius).Contains(new Vector2(at.x, at.z)), $"{what} in {blocker.Id}");
            foreach (ValeriaLayout.Exit exit in ValeriaLayout.Exits)
                Assert.Greater((exit.Position - at).magnitude, 9f, $"{what} at {exit.Id}");
            foreach (Vector2 start in ValeriaLayout.PlayerStarts)
                Assert.Greater((start - new Vector2(at.x, at.z)).magnitude, 5f, $"{what} at a start");
            foreach (PropSpot prop in PlaceEventGround.Solid(ValeriaDressing.Generate().Concat(ValeriaDressing.Stories())))
                Assert.Greater(PlaceEventGround.Distance(at, prop), radius, $"{what} in {prop.Piece} {prop.Position}");
            PlaceEventGround.FreeOfCamps(ValeriaEventPlan.MapId, at, radius, what);
        }

        static Rect Wider(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + by * 2f, r.height + by * 2f);

        [Test]
        public void Places_AreFree()
        {
            Free(ValeriaEventPlan.Churchyard, 1f, "church crate");
            Free(ValeriaEventPlan.Lantern, 1f, "lantern");
            StreetCourse course = RunawayHay.Course();
            Free(course.Point(course.Length) - course.Way(course.Length) * 3.4f, 1f, "hay crate");
            foreach (var (at, yaw) in ValeriaEventPlan.TraderSpots)
            {
                Free(at, 1.2f, "trader");
                Free(StuckTrader.WorkAt(at, yaw), 0.5f, "wheel");
                foreach (SuburbsLayout.Road road in ValeriaLayout.Roads)
                    Assert.Greater(road.DistanceTo(new Vector2(at.x, at.z)), road.HalfWidth + 0.6f, $"trader {at} stands on {road.Id}");
            }
        }

        [Test]
        public void Hens_StayOutOfTheHouses_AndFourCarrySomething()
        {
            StreetCourse course = HenRun.Course();
            for (int hen = 0; hen < HenRun.Hens; hen++)
                for (float t = 0f; t < HenRun.SecondsOf(course); t += 0.2f)
                {
                    float s = HenRun.AlongOf(hen, t);
                    if (s < 0f || s > course.Length)
                        continue;
                    Vector3 way = course.Way(s), at = course.Point(s) + new Vector3(way.z, 0f, -way.x) * HenRun.SideOf(hen, t);
                    foreach (ValeriaLayout.Structure house in ValeriaLayout.Structures)
                        Assert.IsFalse(house.Inside(at, 0.3f), $"{house.Id} at {at}");
                }
            Assert.AreEqual(4, Enumerable.Range(0, HenRun.Hens).Count(HenRun.Carries));
        }

        [Test]
        public void Fog_ComesAndGoesSlowly_AndEnemiesAreNeverBlind()
        {
            Assert.AreEqual(0f, PondFog.Thick(0f));
            Assert.AreEqual(1f, PondFog.Thick(PondFog.Rise + 1f));
            Assert.AreEqual(0f, PondFog.Thick(PondFog.Seconds), 1e-4f);
            Assert.AreEqual(1f, PondFog.SightAt(0f));
            Assert.AreEqual(PondFog.Sight, PondFog.SightAt(1f), 1e-4f);
        }

        [Test]
        public void TheCalled_StandApart()
        {
            for (int i = 0; i < 12; i++)
                for (int k = 0; k < i; k++)
                    Assert.Greater((PlaceCall.Seat(i) - PlaceCall.Seat(k)).magnitude, 1.2f, $"{i} and {k}");
        }
    }
}
