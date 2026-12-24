using System.Linq;
using Dustline.Loot;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // The five events of the Suburbs, without a scene.
    public class SuburbsEventTests
    {
        const float Duration = 1200f;

        static readonly SuburbsEvent[] Kinds = (SuburbsEvent[])System.Enum.GetValues(typeof(SuburbsEvent));

        static System.Collections.Generic.List<PropSpot> Props() =>
            PlaceEventGround.Solid(SuburbsDressing.Generate().Concat(SuburbsDressing.OnRoads()).Concat(SuburbsDressing.Stories()));

        [Test]
        public void Plan_TwoDifferentOnes_InTheirWindows_SameSeedSamePlan() =>
            PlaceEventGround.Plan(Kinds.Length, Duration, seed => SuburbsEventPlan.Roll(seed, Duration));

        [Test]
        public void EveryEvent_HasItsWords()
        {
            Assert.AreEqual(Kinds.Length, Kinds.Select(SuburbsEventPlan.Banner).Distinct().Count());
            Assert.AreEqual(Kinds.Length, Kinds.Select(SuburbsEventPlan.MapLabel).Distinct().Count());
        }

        [Test]
        public void EverythingIsOver_BeforeTheStorm()
        {
            Assert.Less(IceCreamTruck.SecondsOf(IceCreamTruck.Course()), IceCreamTruck.MostSeconds - 20f, "time to wait for people in the way");
            PlaceEventGround.Times(Duration, Mathf.Max(IceCreamTruck.MostSeconds + IceCreamTruck.StopSeconds, PowerBack.Seconds, CarAlarms.Seconds, ClosingSale.Seconds, FireDrill.Seconds));
        }

        [Test]
        public void EverythingFound_IsInTheCatalog()
        {
            var catalog = Resources.Load<ItemCatalog>("ItemCatalog");
            Assert.IsNotNull(catalog);
            foreach (string id in PowerBack.Prize)
                Assert.IsTrue(catalog.TryGet(id, out _), id);
        }

        // ---------- the ice cream truck ----------

        [Test]
        public void Truck_KeepsToTheStreet_AndTouchesNothing()
        {
            var props = Props();
            StreetCourse course = IceCreamTruck.Course();
            foreach (var (s, p) in PlaceEventGround.Sweep(course))
            {
                foreach (SuburbsLayout.Building house in SuburbsLayout.Buildings)
                    Assert.IsFalse(house.Footprint.Contains(new Vector2(p.x, p.z)), $"{house.Id} at {s} m");
                foreach (PropSpot prop in props)
                    Assert.Greater(PlaceEventGround.Distance(p, prop), 0.3f, $"{prop.Piece} {prop.Position} at {s} m");
            }
            for (float s = 0f; s <= course.Length; s += 1f)
                Assert.IsTrue(SuburbsLayout.Roads.Any(r => r.Kind == RoadKind.Street && r.DistanceTo(new Vector2(course.Point(s).x, course.Point(s).z)) < r.HalfWidth), $"off the street at {s} m");
        }

        [Test]
        public void Truck_StopsInOrder_AndTheLastBoxFallsOnItsStreet()
        {
            StreetCourse course = IceCreamTruck.Course();
            float last = 0f;
            foreach (Vector3 stop in SuburbsEventPlan.TruckStops)
            {
                float s = course.Nearest(stop);
                Assert.Less((course.Point(s) - stop).magnitude, 1f, stop.ToString());
                Assert.Greater(s, last + 25f);
                last = s;
            }
            Assert.Greater(course.Length, last + 25f);
        }

        // ---------- the places ----------

        static void Free(Vector3 at, float radius, string what)
        {
            foreach (SuburbsLayout.Building house in SuburbsLayout.Buildings)
                Assert.IsFalse(new Rect(house.Footprint.x - radius, house.Footprint.y - radius, house.Footprint.width + radius * 2f, house.Footprint.height + radius * 2f).Contains(new Vector2(at.x, at.z)), $"{what} in {house.Id}");
            foreach (var exit in SuburbsLayout.Extractions)
                Assert.Greater((exit.Position - at).magnitude, 9f, $"{what} at {exit.Id}");
            foreach (Vector2 start in SuburbsLayout.PlayerStarts)
                Assert.Greater((start - new Vector2(at.x, at.z)).magnitude, 6f, $"{what} at a start");
            foreach (PropSpot prop in Props())
                Assert.Greater(PlaceEventGround.Distance(at, prop), radius, $"{what} in {prop.Piece} {prop.Position}");
            PlaceEventGround.FreeOfCamps(SuburbsEventPlan.MapId, at, radius, what);
        }

        [Test]
        public void Places_AreFree()
        {
            Free(SuburbsEventPlan.Machine, 1f, "lotto machine");
            Free(PowerBack.Front, 0.8f, "lever");
            Free(SuburbsEventPlan.Boot, 0.9f, "boot");
            Free(SuburbsEventPlan.LostAndFound, 1f, "lost and found");
            Free(SuburbsEventPlan.Store, ClosingSale.Width * 0.5f + 0.6f, "store room");
            Free(SuburbsEventPlan.Yard, 1.5f, "yard");
            StreetCourse course = IceCreamTruck.Course();
            Free(course.Point(course.Length) - course.Way(course.Length) * 3.7f, 1f, "ice cream box");
        }

        // The blinkers sit on cars that really stand there.
        [Test]
        public void Alarms_AreOnCarsOfTheMap_AndTheBootIsBehindTheLast()
        {
            var props = Props();
            foreach (var (at, half) in SuburbsEventPlan.Cars)
                Assert.IsTrue(props.Any(p => p.Piece.StartsWith("Car_") && (p.Position - at).magnitude < 0.6f), $"no car at {at}");
            var (last, size) = SuburbsEventPlan.Cars[SuburbsEventPlan.Cars.Length - 1];
            Assert.That((SuburbsEventPlan.Boot - last).magnitude, Is.InRange(size.z + 0.8f, size.z + 2f));
        }

        [Test]
        public void Shutter_OpensAndShuts_WithinTheSixtySeconds()
        {
            Assert.AreEqual(0f, ClosingSale.OpenAt(0f));
            Assert.AreEqual(1f, ClosingSale.OpenAt(ClosingSale.RollSeconds));
            Assert.AreEqual(1f, ClosingSale.OpenAt(ClosingSale.Seconds - ClosingSale.RollSeconds), 1e-4f);
            Assert.AreEqual(0f, ClosingSale.OpenAt(ClosingSale.Seconds));
        }

        [Test]
        public void Shutter_WaitsForWhoeverStandsUnderIt()
        {
            Assert.IsTrue(ClosingSale.Inside(new Vector3(0.8f, 0f, 0.4f)), "beside the crate");
            Assert.IsTrue(ClosingSale.Inside(new Vector3(0f, 0f, ClosingSale.Depth * 0.5f + 0.3f)), "under the shutter");
            Assert.IsFalse(ClosingSale.Inside(new Vector3(0f, 0f, ClosingSale.Depth * 0.5f + 0.8f)), "in front");
        }
    }
}
