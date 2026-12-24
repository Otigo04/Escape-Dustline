using System.Collections.Generic;
using System.Linq;
using Dustline.Raid;
using NUnit.Framework;
using UnityEngine;

namespace Dustline.Tests
{
    // What the event tests of Valeria and the Suburbs measure with: the solid things of a map, by its plan.
    static class PlaceEventGround
    {
        static readonly string[] solid = { "Car_", "Wreck_", "Roadblock", "Sandbags", "HayCart", "HayBale", "Haystack", "Tree_", "Lamp", "Pole_", "Bench", "Fountain" };

        public static List<PropSpot> Solid(IEnumerable<PropSpot> props) => props.Where(p => solid.Any(s => p.Piece.StartsWith(s))).ToList();

        // from a point to the turned box of a prop, 0 inside it
        public static float Distance(Vector3 p, PropSpot prop)
        {
            Vector3 size = ValeriaKit.Info(prop.Piece).Size, local = Quaternion.Euler(0f, -prop.Yaw, 0f) * (p - prop.Position);
            return new Vector2(Mathf.Max(0f, Mathf.Abs(local.x) - size.x * 0.5f), Mathf.Max(0f, Mathf.Abs(local.z) - size.z * 0.5f)).magnitude;
        }

        // The outline of what drives there, every half meter of its way.
        public static IEnumerable<(float s, Vector3 at)> Sweep(StreetCourse course)
        {
            for (float s = 0f; s <= course.Length; s += 0.5f)
            {
                Vector3 at = course.Point(s), way = course.Way(s), side = new Vector3(way.z, 0f, -way.x);
                foreach (float along in new[] { -1f, -0.5f, 0f, 0.5f, 1f })
                    foreach (float across in new[] { -1f, 0f, 1f })
                        yield return (s, at + way * (course.HalfLength * along) + side * (course.HalfWidth * across));
            }
        }

        public static void Plan(int kinds, float duration, System.Func<int, PlannedPlaceEvent[]> roll)
        {
            var seen = new HashSet<int>();
            for (int seed = 0; seed < 300; seed++)
            {
                PlannedPlaceEvent[] plan = roll(seed);
                CollectionAssert.AreEqual(plan, roll(seed));
                Assert.AreEqual(2, plan.Length);
                Assert.AreNotEqual(plan[0].Kind, plan[1].Kind, $"seed {seed}");
                for (int i = 0; i < plan.Length; i++)
                    Assert.That(plan[i].At / duration, Is.InRange(PlaceEventPlan.Windows[i].x - 1e-4f, PlaceEventPlan.Windows[i].y + 1e-4f));
                seen.UnionWith(plan.Select(p => p.Kind));
            }
            Assert.AreEqual(kinds, seen.Count, "every one of them comes up");
        }

        public static void Times(float duration, float longest)
        {
            Vector2[] windows = PlaceEventPlan.Windows;
            Assert.Greater((windows[1].x - windows[0].y) * duration, longest + CheckpointAgenda.Calm, "calm between the two");
            Assert.Less(windows[1].y * duration + longest, duration - 120f, "over before the storm");
            Assert.Less(longest, CheckpointAgenda.LastStart, "one that starts last is still done before the last call");
        }

        public static void FreeOfCamps(string map, Vector3 at, float radius, string what)
        {
            foreach (CampPlan.Site site in CampPlan.Sites(map))
                Assert.Greater((site.At - at).magnitude, 6f + radius, $"{what} at camp {site.Id}");
        }
    }
}
